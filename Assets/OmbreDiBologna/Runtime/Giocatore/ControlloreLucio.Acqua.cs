using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Acqua, tuffi e danni da caduta di Lucio. Dai PuntoTuffo salta con il tasto (o da solo sul bordo in corsa
    /// libera) verso il bersaglio in acqua. Nell'acqua alta nuota con il MotoreNuoto, si immerge con
    /// l'accovacciata ed esce aggrappandosi alla sponda. L'acqua profonda attutisce qualsiasi caduta; altrove
    /// la caduta toglie salute e, se la finisce, Lucio torna alla partenza (una sconfitta, vedi
    /// ControlloreLucio.Combattimento.cs).
    /// </summary>
    public sealed partial class ControlloreLucio
    {
        [SerializeField] ConfigAcqua configAcqua;
        [SerializeField] ConfigSalute configSalute;

        MotoreNuoto nuoto;
        MisuraCaduta caduta;
        Salute salute;
        float durataTuffo;
        float tempoTuffo;
        float prossimoCerchioNuoto;

        public bool InAcqua => nuoto.Attivo;
        public bool Immersa => nuoto.Immersa;
        public float Respiro => nuoto.Respiro;
        /// <summary>Dal lancio da un PuntoTuffo fino all'acqua o al terreno.</summary>
        public bool InTuffo { get; private set; }
        /// <summary>Avanzo del tuffo da 0 a 1 fino all'arrivo previsto; zero fuori dal tuffo.</summary>
        public float ProgressoTuffo => InTuffo && durataTuffo > 0f ? Mathf.Clamp01(tempoTuffo / durataTuffo) : 0f;
        public float SaluteAttuale => salute.Valore;

        public void ImpostaAcquaESalute(ConfigAcqua configAcqua, ConfigSalute configSalute)
        {
            this.configAcqua = configAcqua;
            this.configSalute = configSalute;
        }

        void PreparaAcquaESalute()
        {
            nuoto = new MotoreNuoto(configAcqua);
            caduta = new MisuraCaduta();
            salute = new Salute(configSalute.SaluteMassima);
        }

        /// <summary>Tuffo da un PuntoTuffo davanti: con il tasto o, in corsa libera, da solo sul bordo.</summary>
        bool ProvaTuffo(bool salto)
        {
            var piedi = transform.position;
            var avanti = transform.forward;
            var automatico = comandi.CorsaLibera && sensori.BordoDavanti(piedi, avanti);
            if (!salto && !automatico) return false;
            if (!Tuffo.Scegli(piedi, avanti, PuntoTuffo.Tutti(), configAcqua, out var punto)) return false;
            if (!Tuffo.Lancio(piedi, punto.Bersaglio, configAcqua.AltezzaTuffo, config.Gravita, out var lancio, out var durata))
                return false;
            motore.Lancia(lancio, Mathf.Atan2(punto.Avanti.x, punto.Avanti.z) * Mathf.Rad2Deg);
            InTuffo = true;
            durataTuffo = durata;
            tempoTuffo = 0f;
            return true;
        }

        /// <summary>Con i piedi nell'acqua profonda la caduta non conta; nell'acqua alta comincia il nuoto.</summary>
        bool EntraInAcqua()
        {
            var piedi = transform.position;
            if (!Acqua.Cerca(piedi, out var specchio)) return false;
            if (RegoleAcqua.Attutisce(specchio, configAcqua)) caduta.Interrompi();
            if (!RegoleAcqua.Galleggia(specchio.Superficie - piedi.y, configAcqua)) return false;
            InTuffo = false;
            tempoTuffo = 0f;
            ApplicaAltezza(config.AltezzaInPiedi);
            var velocitaIngresso = motore.Velocita.magnitude;
            nuoto.Entra(motore.Velocita, motore.Imbardata);
            EffettiScena.Istanza?.Schizzo(new Vector3(piedi.x, specchio.Superficie, piedi.z), velocitaIngresso);
            prossimoCerchioNuoto = 0f;
            arrampicata.PermettiPresa();
            return true;
        }

        /// <summary>All'atterraggio toglie la salute della caduta; vero se Lucio è tornato alla partenza.</summary>
        bool RegistraCaduta()
        {
            var aTerra = corpo.isGrounded;
            if (aTerra)
            {
                InTuffo = false;
                tempoTuffo = 0f;
            }
            var eraInVolo = caduta.InVolo;
            var altezza = caduta.Aggiorna(aTerra, transform.position.y);
            if (eraInVolo && aTerra)
            {
                tempoDaAtterraggio = 0f;
                velocitaAtterraggio = Mathf.Abs(VelocitaVerticale);
                altezzaAtterraggio = altezza;
            }
            if (altezza <= 0f) return false;
            EffettiScena.Istanza?.PolvereAtterraggio(transform.position, altezza);
            salute.Subisci(DanniCaduta.Calcola(altezza, configSalute));
            if (!salute.Esaurita) return false;
            Sconfiggi();
            return true;
        }

        void AggiornaInAcqua(bool immersione, float dt)
        {
            var piedi = transform.position;
            if (!Acqua.Cerca(piedi, out var specchio) || !RegoleAcqua.RestaANuoto(specchio.Superficie - piedi.y, configAcqua))
            {
                EsciDallAcqua();
                return;
            }
            var ingresso = new IngressoNuoto
            {
                Direzione = DirezioneRelativa.DaTelecamera(comandi.Movimento, telecamera.Imbardata),
                Veloce = comandi.CorsaLibera,
                ImmersionePremuta = immersione,
            };
            var velocita = nuoto.Aggiorna(ingresso, specchio.Superficie - piedi.y, specchio.Nasconde, dt);
            corpo.Move(velocita * dt);
            transform.rotation = Quaternion.Euler(0f, nuoto.Imbardata, 0f);
            var siMuove = ingresso.Direzione.magnitude >= config.SogliaMovimento;
            if (siMuove && !nuoto.Immersa)
            {
                var cfg = EffettiScena.ConfigCorrente;
                if (Time.time >= prossimoCerchioNuoto)
                {
                    prossimoCerchioNuoto = Time.time + cfg.IntervalloCerchiNuoto;
                    EffettiScena.Istanza?.CerchioNuoto(new Vector3(transform.position.x, specchio.Superficie,
                        transform.position.z));
                }
                ProvaAPrendereLaSponda(dt);
            }
        }

        void EsciDallAcqua()
        {
            nuoto.Esci();
            motore.Riprendi(nuoto.Velocita, nuoto.Imbardata);
        }

        /// <summary>Nuotando contro una sponda si aggrappa al bordo, anche senza Appiglio, per uscire.</summary>
        void ProvaAPrendereLaSponda(float dt)
        {
            CercaVicini();
            var mani = transform.position + Vector3.up * configArrampicata.AltezzaMani;
            if (sensori.Bordo(mani, transform.forward, out var bordo)) vicini.Add(bordo);
            arrampicata.Aggiorna(new IngressoArrampicata
            {
                ATerra = false,
                Piedi = transform.position,
                Avanti = transform.forward,
                Vicini = vicini,
            }, dt);
            if (!arrampicata.Appeso) return;
            nuoto.Esci();
            corpo.enabled = false;
        }
    }
}
