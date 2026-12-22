using UnityEngine;
using UnityEngine.Rendering;

namespace OmbreDiBologna
{
    /// <summary>
    /// Gli effetti visivi di scena, senza asset a runtime: il fumo della bomba, la polvere delle cadute, le scintille
    /// delle parate, gli schizzi e i cerchi nell'acqua. I sistemi di particelle sono una piscina riusata, tre per categoria,
    /// con un tetto complessivo di particelle vive (<see cref="ConfigEffetti.MassimoParticelleVive"/>) per restare leggeri
    /// sul Web. I materiali URP Unlit condivisi li crea il builder in <c>Generati/Effetti</c> e li salva qui: nella build
    /// non c'è AssetDatabase. Se la scena non ha il gestore (prove pure) i metodi non fanno nulla.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EffettiScena : MonoBehaviour
    {
        const int Prenotazioni = 64;
        const int ChiaviAlfa = 7;
        const float AltezzaPolvere = 0.05f;
        const float VariazioneVita = 0.35f;
        const float VariazioneVelocita = 0.5f;
        const float VariazioneCerchio = 0.15f;
        const float InclinazioneScintille = 0.35f;
        const float AperturaSchizzo = 0.75f;

        struct Prenotazione
        {
            public float Scadenza;
            public int Quanti;
        }

        [SerializeField] ConfigEffetti config;
        [SerializeField] Material materialeFumo;
        [SerializeField] Material materialePolvere;
        [SerializeField] Material materialeScintille;
        [SerializeField] Material materialeSchizzo;
        [SerializeField] Material materialeCerchio;

        static EffettiScena istanza;
        static ConfigEffetti predefinito;
        readonly Prenotazione[] prenotazioni = new Prenotazione[Prenotazioni];
        int prossimaPrenotazione;
        ParticleSystem[] fumo;
        ParticleSystem[] polvere;
        ParticleSystem[] scintille;
        ParticleSystem[] schizzo;
        ParticleSystem[] cerchio;
        int indiceFumo, indicePolvere, indiceScintille, indiceSchizzo, indiceCerchio;
        bool pronta;

        /// <summary>Il gestore della scena attiva, o null nelle prove senza scena.</summary>
        public static EffettiScena Istanza => istanza != null ? istanza : null;
        public ConfigEffetti Config => config != null ? config : (config = ScriptableObject.CreateInstance<ConfigEffetti>());

        /// <summary>Le costanti gli effetti anche se la scena non ha il gestore (prove e scene di prova).</summary>
        public static ConfigEffetti ConfigCorrente
        {
            get
            {
                if (istanza != null) return istanza.Config;
                if (predefinito == null) predefinito = ScriptableObject.CreateInstance<ConfigEffetti>();
                return predefinito;
            }
        }

        public void Imposta(ConfigEffetti nuovo, Material fumoMat, Material polvereMat, Material scintilleMat,
            Material schizzoMat, Material cerchioMat)
        {
            config = nuovo;
            materialeFumo = fumoMat;
            materialePolvere = polvereMat;
            materialeScintille = scintilleMat;
            materialeSchizzo = schizzoMat;
            materialeCerchio = cerchioMat;
            pronta = false;
            if (Application.isPlaying) Prepara();
        }

        void Awake()
        {
            istanza = this;
            Prepara();
        }

        void OnEnable()
        {
            if (istanza == null) istanza = this;
        }

        void OnDestroy()
        {
            if (istanza == this) istanza = null;
        }

        /// <summary>Crea una volta sola i sistemi della piscina, figli del gestore.</summary>
        public void Prepara()
        {
            if (pronta && fumo != null && fumo.Length > 0 && fumo[0] != null) return;
            var cfg = Config;
            var quanti = Mathf.Max(1, cfg.SistemiPerCategoria);
            fumo = CreaPiscina("Fumo", quanti, materialeFumo, ParticleSystemRenderMode.Billboard, cfg.GravitaFumoNube, true);
            polvere = CreaPiscina("Polvere", quanti, materialePolvere, ParticleSystemRenderMode.Billboard, cfg.GravitaPolvere, false);
            scintille = CreaPiscina("Scintille", quanti, materialeScintille, ParticleSystemRenderMode.Billboard,
                cfg.GravitaScintille, false);
            schizzo = CreaPiscina("Schizzi", quanti, materialeSchizzo, ParticleSystemRenderMode.Billboard, cfg.GravitaSchizzo, false);
            cerchio = CreaPiscina("Cerchi", quanti, materialeCerchio, ParticleSystemRenderMode.HorizontalBillboard, 0f, false);
            foreach (var sistema in cerchio)
            {
                var dimensione = sistema.sizeOverLifetime;
                dimensione.enabled = true;
                dimensione.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.45f, 1f, 1f));
            }
            pronta = true;
        }

        ParticleSystem[] CreaPiscina(string nome, int quanti, Material materiale, ParticleSystemRenderMode modo, float gravita,
            bool curvaFumo)
        {
            var cfg = Config;
            var sistemi = new ParticleSystem[quanti];
            for (var i = 0; i < quanti; i++)
            {
                var go = new GameObject($"{nome} {i}");
                go.transform.SetParent(transform, false);
                var sistema = go.AddComponent<ParticleSystem>();
                sistema.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = sistema.main;
                main.loop = false;
                main.playOnAwake = false;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = cfg.MassimoParticelleSistema;
                main.gravityModifier = gravita;
                main.startColor = Color.white;
                var emission = sistema.emission;
                emission.enabled = false;
                var shape = sistema.shape;
                shape.enabled = false;
                if (curvaFumo)
                {
                    var dimensione = sistema.sizeOverLifetime;
                    dimensione.enabled = true;
                    dimensione.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.18f, 1f, 1f));
                    var colore = sistema.colorOverLifetime;
                    colore.enabled = true;
                }
                else
                {
                    ConfiguraSfumatura(sistema);
                }
                var renderer = go.GetComponent<ParticleSystemRenderer>() ?? go.AddComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = materiale;
                renderer.renderMode = modo;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.alignment = ParticleSystemRenderSpace.View;
                sistemi[i] = sistema;
            }
            return sistemi;
        }

        static void ConfiguraSfumatura(ParticleSystem sistema)
        {
            var colore = sistema.colorOverLifetime;
            colore.enabled = true;
            var gradiente = new Gradient();
            gradiente.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0.5f, 0.55f), new GradientAlphaKey(0f, 1f) });
            colore.color = gradiente;
        }

        /// <summary>La nube della bomba: sbuffi che si gonfiano fino al raggio e svaniscono nell'ultima parte della durata.</summary>
        public void NubeFumo(Vector3 centro, float raggio, float durata, float suolo = float.NegativeInfinity)
        {
            if (raggio <= 0f || durata <= 0f) return;
            var cfg = Config;
            var quanti = Prenota(cfg.ParticelleNube, Time.time, durata);
            if (quanti <= 0) return;
            var sistema = Scegli(fumo, ref indiceFumo);
            if (sistema == null) return;
            ConfiguraCurveNube(sistema, durata, cfg);
            if (!sistema.isPlaying) sistema.Play();
            for (var i = 0; i < quanti; i++)
            {
                var direzione = Random.onUnitSphere;
                var dentro = direzione * (Random.value * raggio * cfg.DispersioneNube);
                var posto = centro + dentro;
                posto.y = PolvereCaduta.SopraIlSuolo(posto.y, suolo, raggio * cfg.DimensioneSbuffoNube);
                var parametri = new ParticleSystem.EmitParams
                {
                    position = posto,
                    velocity = direzione * cfg.VelocitaSbuffoNube,
                    startLifetime = durata,
                    startSize = raggio * cfg.DimensioneSbuffoNube,
                    startColor = Color.white,
                    rotation = Random.Range(0f, 360f),
                };
                sistema.Emit(parametri, 1);
            }
        }

        static void ConfiguraCurveNube(ParticleSystem sistema, float durata, ConfigEffetti cfg)
        {
            var crescita = Mathf.Clamp(cfg.CrescitaNube / durata, 0.01f, 0.99f);
            var curva = AnimationCurve.Linear(0f, CrescitaNube.ScalaIniziale, crescita, 1f);
            curva.AddKey(new Keyframe(1f, 1f, 0f, 0f));
            var dimensione = sistema.sizeOverLifetime;
            dimensione.enabled = true;
            dimensione.size = new ParticleSystem.MinMaxCurve(1f, curva);
            var colore = sistema.colorOverLifetime;
            colore.enabled = true;
            var gradiente = new Gradient();
            // Un Gradient tiene al massimo otto chiavi: una piena all'inizio, le altre dentro la dissolvenza.
            var alfa = new GradientAlphaKey[ChiaviAlfa];
            alfa[0] = new GradientAlphaKey(1f, 0f);
            for (var i = 1; i < ChiaviAlfa; i++)
            {
                var t = Mathf.Lerp(1f - cfg.DissolvenzaNube, 1f, (i - 1) / (float)(ChiaviAlfa - 2));
                alfa[i] = new GradientAlphaKey(CrescitaNube.Alfa(t * durata, durata, cfg.DissolvenzaNube), t);
            }
            gradiente.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, alfa);
            colore.color = gradiente;
        }

        /// <summary>La polvere di un atterraggio: sotto la soglia non se ne alza; sopra cresce con l'altezza.</summary>
        public void PolvereAtterraggio(Vector3 punto, float altezza)
        {
            var cfg = Config;
            if (!PolvereCaduta.SopraSoglia(altezza, cfg)) return;
            EmettiPolvere(punto, PolvereCaduta.Particelle(altezza, cfg), PolvereCaduta.Dimensione(altezza, cfg),
                cfg.RaggioPolvereCaduta, cfg.VitaPolvere);
        }

        /// <summary>La polvere sotto il corpo di una guardia abbattuta.</summary>
        public void PolvereCorpo(Vector3 punto)
        {
            var cfg = Config;
            EmettiPolvere(punto, cfg.ParticellePolvereCorpo, cfg.DimensionePolvere, cfg.RaggioPolvereCorpo, cfg.VitaPolvere);
        }

        void EmettiPolvere(Vector3 punto, int richiesti, float dimensione, float raggio, float vita)
        {
            if (richiesti <= 0 || dimensione <= 0f) return;
            var cfg = Config;
            var quanti = Prenota(richiesti, Time.time, vita);
            if (quanti <= 0) return;
            var sistema = Scegli(polvere, ref indicePolvere);
            if (sistema == null) return;
            if (!sistema.isPlaying) sistema.Play();
            for (var i = 0; i < quanti; i++)
            {
                var angolo = Random.value * 2f * Mathf.PI;
                var direzione = new Vector3(Mathf.Cos(angolo), 0f, Mathf.Sin(angolo));
                var distanza = Random.value * raggio;
                var parametri = new ParticleSystem.EmitParams
                {
                    position = punto + direzione * distanza + Vector3.up * PolvereCaduta.SopraIlSuolo(AltezzaPolvere, 0f, dimensione),
                    velocity = direzione * (cfg.VelocitaPolvere * Random.Range(0.4f, 1f)) +
                               Vector3.up * (cfg.VelocitaPolvere * Random.Range(0.3f, 1f)),
                    startLifetime = vita * Random.Range(1f - VariazioneVita, 1f),
                    startSize = dimensione,
                    startColor = Color.white,
                    rotation = Random.Range(0f, 360f),
                };
                sistema.Emit(parametri, 1);
            }
        }

        /// <summary>Le scintille al punto fra le due lame quando una parata ferma il colpo.</summary>
        public void Scintille(Vector3 punto)
        {
            var cfg = Config;
            var quanti = Prenota(cfg.ParticelleScintille, Time.time, cfg.VitaScintille);
            if (quanti <= 0) return;
            var sistema = Scegli(scintille, ref indiceScintille);
            if (sistema == null) return;
            if (!sistema.isPlaying) sistema.Play();
            for (var i = 0; i < quanti; i++)
            {
                var direzione = Random.onUnitSphere;
                direzione = (direzione + Vector3.up * (InclinazioneScintille * Mathf.Abs(direzione.y))).normalized;
                var parametri = new ParticleSystem.EmitParams
                {
                    position = punto,
                    velocity = direzione * (cfg.VelocitaScintille * Random.Range(1f - VariazioneVelocita, 1f)),
                    startLifetime = cfg.VitaScintille * Random.Range(1f - VariazioneVita, 1f),
                    startSize = cfg.DimensioneScintille,
                    startColor = Color.white,
                    rotation = Random.Range(0f, 360f),
                };
                sistema.Emit(parametri, 1);
            }
        }

        /// <summary>Lo schizzo e il cerchio quando Lucio entra in acqua, proporzionati alla velocità d'ingresso.</summary>
        public void Schizzo(Vector3 punto, float velocita)
        {
            var cfg = Config;
            var gocce = Schizzi.Particelle(velocita, cfg);
            EmettiGocce(punto, gocce);
            EmettiCerchio(punto, Schizzi.RaggioCerchio(velocita, cfg));
        }

        /// <summary>Il cerchio piccolo che si allarga mentre Lucio nuota a galla.</summary>
        public void CerchioNuoto(Vector3 punto)
        {
            var cfg = Config;
            EmettiCerchio(punto, cfg.RaggioCerchioNuoto);
        }

        void EmettiGocce(Vector3 punto, int richieste)
        {
            if (richieste <= 0) return;
            var cfg = Config;
            var quanti = Prenota(richieste, Time.time, cfg.VitaSchizzo);
            if (quanti <= 0) return;
            var sistema = Scegli(schizzo, ref indiceSchizzo);
            if (sistema == null) return;
            if (!sistema.isPlaying) sistema.Play();
            for (var i = 0; i < quanti; i++)
            {
                var angolo = Random.value * 2f * Mathf.PI;
                var orizzontale = new Vector3(Mathf.Cos(angolo), 0f, Mathf.Sin(angolo));
                var velocita = cfg.VelocitaSchizzo * Random.Range(0.6f, 1f);
                var parametri = new ParticleSystem.EmitParams
                {
                    position = punto + orizzontale * (Random.value * 0.15f),
                    velocity = orizzontale * (velocita * AperturaSchizzo) + Vector3.up * velocita,
                    startLifetime = cfg.VitaSchizzo * Random.Range(1f - VariazioneVita, 1f),
                    startSize = cfg.DimensioneSchizzo,
                    startColor = Color.white,
                    rotation = Random.Range(0f, 360f),
                };
                sistema.Emit(parametri, 1);
            }
        }

        void EmettiCerchio(Vector3 punto, float raggio)
        {
            var cfg = Config;
            if (raggio <= 0f) return;
            var richiesti = Mathf.Max(1, cfg.ParticelleCerchio);
            var quanti = Prenota(richiesti, Time.time, cfg.VitaCerchio);
            if (quanti <= 0) return;
            var sistema = Scegli(cerchio, ref indiceCerchio);
            if (sistema == null) return;
            if (!sistema.isPlaying) sistema.Play();
            for (var i = 0; i < quanti; i++)
            {
                var scala = 1f + Random.Range(-VariazioneCerchio, VariazioneCerchio);
                var parametri = new ParticleSystem.EmitParams
                {
                    position = punto,
                    velocity = Vector3.zero,
                    startLifetime = cfg.VitaCerchio * Random.Range(1f - VariazioneVita, 1f),
                    startSize = raggio * 2f * Mathf.Max(0.1f, scala),
                    startColor = Color.white,
                    rotation = Random.Range(0f, 360f),
                };
                sistema.Emit(parametri, 1);
            }
        }

        /// <summary>Tiene il conto delle particelle vive prenotate e non ne fa superare il tetto.</summary>
        int Prenota(int richiesti, float ora, float vita)
        {
            var cfg = Config;
            var vive = 0;
            for (var i = 0; i < prenotazioni.Length; i++)
                if (prenotazioni[i].Scadenza > ora) vive += prenotazioni[i].Quanti;
            var libere = Mathf.Max(0, cfg.MassimoParticelleVive - vive);
            var quanti = Mathf.Min(richiesti, Mathf.Min(libere, cfg.MassimoParticelleSistema));
            if (quanti <= 0) return 0;
            prenotazioni[prossimaPrenotazione] = new Prenotazione { Scadenza = ora + Mathf.Max(0.01f, vita), Quanti = quanti };
            prossimaPrenotazione = (prossimaPrenotazione + 1) % prenotazioni.Length;
            return quanti;
        }

        static ParticleSystem Scegli(ParticleSystem[] piscina, ref int indice)
        {
            if (piscina == null || piscina.Length == 0) return null;
            var sistema = piscina[indice % piscina.Length];
            indice = (indice + 1) % piscina.Length;
            return sistema;
        }
    }
}
