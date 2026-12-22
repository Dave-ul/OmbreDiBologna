using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Le prove in Play mode dell'epilogo (missione 8): la scelta di partire o restare con il conto alto e basso, la
    /// Compagnia e i cavalli accesi dal giudizio, il destino che si sposta alla porta o sui tetti, il testo finale e i
    /// titoli di coda. Poi il conto di Nerina che nasce dalla missione 7B (senza caccia o con caccia e guardie abbattute) e
    /// il salvataggio a metà epilogo, ripreso col rientro in Play di missione-salvataggio.
    /// </summary>
    public static partial class ProvaMissione
    {
        const string NomeCompagnia = "Compagnia del Portico";
        const string NomeFratelli = "I fratelli alla porta";
        const int IndiceVascheEpilogo = 0;
        const int IndiceNerinaEpilogo = 1;
        const int IndiceDestinoEpilogo = 2;
        /// <summary>Quanto si aspetta che la scena abbia acceso Compagnia, cavalli e destino.</summary>
        const float AttesaInizioEpilogo = 1.2f;
        /// <summary>Secondi dopo l'apertura dei titoli in più del testo finale, per fotografare i crediti già in movimento.</summary>
        const float AttesaScorrimentoTitoli = 1.5f;

        static LuogoMissione vascheEpilogo;
        static LuogoMissione nerinaEpilogo;
        static LuogoMissione destinoEpilogo;
        static Vector3 destinoInizialeEpilogo;
        static Transform fratelliEpilogo;
        static GestoreMissione gestoreEpilogo;
        static bool preparatoEpilogo;
        static float prossimoTastoEpilogo;
        static bool verificateEpilogo;
        static bool compagniaOkEpilogo;
        static bool cavalliOkEpilogo;
        static int cavalliAttiviEpilogo = -1;
        static bool destinoOkEpilogo;
        static bool dialogoGiustoEpilogo;
        static bool dialogoVistoEpilogo;
        static bool scegliEpilogo = true;
        static string erroreEpilogo = "";
        static bool titoliApertiEpilogo;
        static float inizioTitoliReale;
        static bool titoliOkEpilogo;
        static bool testoFinaleOkEpilogo;
        static bool menuCaricatoEpilogo;
        static bool salvatoEpilogo;
        static int indiceRipresoEpilogo = -1;
        static bool cacciaEpilogo;
        static bool guardiaCadutaEpilogo;
        static bool battutaLettaEpilogo;
        static string battutaHudEpilogo = "";
        static string battutaAttesaEpilogo = "";
        static int valoreContoEpilogo = int.MinValue;
        static int abbattuteEpilogo = -1;
        static RegoleConto regoleContoProva;
        static FinaliEpilogo finaliProva;

        static bool EUnaEpilogo(string prova) =>
            prova is EpilogoParti or EpilogoResta or EpilogoContoAlto or EpilogoContoBasso or EpilogoSalvataggio or
                EpilogoFoto;

        static bool EUnEpilogoConto(string prova) => prova is EpilogoContoAlto or EpilogoContoBasso;

        static bool EUnSalvataggioEpilogo(string prova) => prova == EpilogoSalvataggio;

        /// <summary>La scena si ricarica a metà Play: i riferimenti vecchi sono distrutti, si cercano di nuovo.</summary>
        static void AzzeraEpilogo()
        {
            vascheEpilogo = null;
            nerinaEpilogo = null;
            destinoEpilogo = null;
            destinoInizialeEpilogo = Vector3.zero;
            fratelliEpilogo = null;
            gestoreEpilogo = null;
            preparatoEpilogo = false;
            prossimoTastoEpilogo = 0f;
            verificateEpilogo = false;
            compagniaOkEpilogo = false;
            cavalliOkEpilogo = false;
            cavalliAttiviEpilogo = -1;
            destinoOkEpilogo = false;
            dialogoGiustoEpilogo = false;
            dialogoVistoEpilogo = false;
            scegliEpilogo = true;
            erroreEpilogo = "";
            titoliApertiEpilogo = false;
            inizioTitoliReale = 0f;
            titoliOkEpilogo = false;
            testoFinaleOkEpilogo = false;
            menuCaricatoEpilogo = false;
            salvatoEpilogo = false;
            indiceRipresoEpilogo = -1;
            cacciaEpilogo = false;
            guardiaCadutaEpilogo = false;
            battutaLettaEpilogo = false;
            battutaHudEpilogo = "";
            battutaAttesaEpilogo = "";
            valoreContoEpilogo = int.MinValue;
            abbattuteEpilogo = -1;
            SceneManager.sceneLoaded -= SuScenaMenuEpilogo;
            fotoEpilogo = 0;
            tempoFotoEpilogo = -1f;
            inizioFotoEpilogo = -1f;
            fotogrammaInizioFotoEpilogo = 0;
            fotoPreparataEpilogo = false;
            orarioFotoEpilogo = false;
            pannelloTitoliEpilogo = false;
            codaTitoliEpilogo = null;
            secondiTestoFinaleEpilogo = FasiTitoli.SecondiTestoPredefiniti;
            dissolvenzaTestoFinaleEpilogo = FasiTitoli.DissolvenzaPredefinita;
        }

        /// <summary>Il conto già scritto per le prove che non partono dalla 7B: alto (parti) o basso (resta).</summary>
        static void PreparaSalvataggioEpilogo(bool alto)
        {
            var dati = new DatiSalvataggio { MissioneId = IdEpilogo, IndiceObiettivo = 0 };
            dati.Conto["conto-di-prova"] = new Dictionary<string, int>(StringComparer.Ordinal)
            {
                ["valore"] = alto ? 9 : -1,
            };
            FileJson.Scrivi(PercorsiDati.Salvataggio, CodiceSalvataggio.Scrivi(dati));
        }

        static LuogoMissione LuogoInattivo(string id) =>
            Object.FindObjectsByType<LuogoMissione>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(l => l.Id == id);

        static void PreparaEpilogo()
        {
            if (preparatoEpilogo) return;
            preparatoEpilogo = true;
            // Le vasche non hanno un LuogoMissione nell'epilogo: quello della missione 2 basta per la direzione dell'acqua.
            vascheEpilogo = Luogo(MissioniDelGioco.VascheTintori) ?? LuogoInattivo(MissioniDelGioco.VascheTintori);
            nerinaEpilogo = vascheEpilogo != null
                ? LuogoPiuVicino(MissioniDelGioco.Nerina, vascheEpilogo.Posizione)
                : Luogo(MissioniDelGioco.Nerina);
            destinoEpilogo = Luogo(MissioniDelGioco.Destino);
            destinoInizialeEpilogo = destinoEpilogo != null ? destinoEpilogo.Posizione : Vector3.zero;
            // Il gruppo dei fratelli sta all'origine: la posizione vera è quella di Annibale, il primo dei due.
            var gruppoFratelli = GameObject.Find(NomeFratelli);
            fratelliEpilogo = gruppoFratelli != null
                ? gruppoFratelli.GetComponentsInChildren<Transform>(true)
                      .FirstOrDefault(pezzo => pezzo.name.StartsWith("Annibale", StringComparison.Ordinal)) ??
                  gruppoFratelli.transform
                : null;
            righe.Add(string.Format(CultureInfo.InvariantCulture,
                "epilogo: vasche {0}, Nerina {1}, destino {2}, fratelli {3}",
                vascheEpilogo != null ? F(vascheEpilogo.Posizione) : "-",
                nerinaEpilogo != null ? F(nerinaEpilogo.Posizione) : "-",
                destinoEpilogo != null ? F(destinoEpilogo.Posizione) : "-",
                fratelliEpilogo != null ? F(fratelliEpilogo.position) : "-"));
        }

        static void EseguiEpilogo(string prova, float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            // La scena ricaricata dalla 7B porta il gestore nuovo: i riferimenti dell'epilogo vanno cercati di nuovo.
            if (gestore.Avanzamento.Missione.Id == IdEpilogo && gestoreEpilogo != gestore)
            {
                gestoreEpilogo = gestore;
                preparatoEpilogo = false;
                regista = Object.FindAnyObjectByType<RegistaDialoghi>();
            }
            if (gestore.Avanzamento.Missione.Id != IdEpilogo)
            {
                if (EUnEpilogoConto(prova)) EseguiEpilogoConto(t, lucio, gestore, prova == EpilogoContoAlto);
                return;
            }
            PreparaEpilogo();
            if (prova == EpilogoParti || prova == EpilogoResta)
                EseguiEpilogoDueEsiti(t, lucio, gestore, prova == EpilogoParti);
            else if (EUnSalvataggioEpilogo(prova))
                EseguiEpilogoSalvataggio(t, lucio, gestore);
            else if (EUnEpilogoConto(prova))
                ControllaDialogoEpilogo(gestore, prova == EpilogoContoAlto ? RegoleEpilogo.DialogoAlto : RegoleEpilogo.DialogoBasso, t);
            else if (prova == EpilogoFoto)
                EseguiEpilogoFoto(t, lucio, gestore);
        }

        /// <summary>La partenza o l'arrivo: la strada/porta dista sempre un poco, così il Raggiungi non si chiude per errore.</summary>
        static Vector3 AppoggioEpilogo()
        {
            if (nerinaEpilogo == null) return Vector3.zero;
            var nerina = nerinaEpilogo.Posizione;
            var via = vascheEpilogo != null ? Piatto(nerina - vascheEpilogo.Posizione) : Vector3.forward;
            return new Vector3(nerina.x + via.x * 1.2f, nerina.y, nerina.z + via.z * 1.2f);
        }

        /// <summary>
        /// I due esiti: si va alle vasche, si parla con Nerina (1 o 2 sulla scelta), si verifica che il destino sia dove
        /// dice la scelta e si arriva. A missione riuscita si aspettano i titoli di coda.
        /// </summary>
        static void EseguiEpilogoDueEsiti(float t, ControlloreLucio lucio, GestoreMissione gestore, bool parti)
        {
            GuidaDialogoEpilogo(t, gestore, !parti);
            var atteso = parti ? RegoleEpilogo.DialogoAlto : RegoleEpilogo.DialogoBasso;
            dialogoGiustoEpilogo = dialogoVistoEpilogo &&
                                   string.Equals(DialogoNerinaDelEpilogo(gestore), atteso, StringComparison.Ordinal);
            if (!verificateEpilogo && t >= AttesaInizioEpilogo)
            {
                verificateEpilogo = true;
                VerificaRiquadriEpilogo(parti);
                righe.Add($"epilogo: dialogo atteso {atteso}, obiettivo " +
                          $"\"{DialogoNerinaDelEpilogo(gestore)}\", visto {dialogoVistoEpilogo}");
                righe.Add(string.Format(CultureInfo.InvariantCulture,
                    "epilogo {0}: Compagnia {1}, cavalli attivi {2}, salvataggio giudizio {3}",
                    parti ? "parti" : "resta", compagniaOkEpilogo, cavalliAttiviEpilogo,
                    gestore.GiudizioDelConto()));
            }
            if (gestore.Stato == StatoMissione.Riuscita)
            {
                AttendiTitoli(parti);
                return;
            }
            switch (gestore.IndiceObiettivo)
            {
                case IndiceVascheEpilogo:
                    Porta(lucio, AppoggioEpilogo());
                    return;
                case IndiceNerinaEpilogo:
                    Porta(lucio, AppoggioEpilogo());
                    return;
                case IndiceDestinoEpilogo:
                    if (!destinoOkEpilogo && destinoEpilogo != null)
                    {
                        destinoOkEpilogo = DestinoDoveDiceLaScelta(parti);
                        righe.Add(string.Format(CultureInfo.InvariantCulture, "destino dopo la scelta {0}: {1} ({2})",
                            parti ? "parti" : "resta", destinoOkEpilogo, F(destinoEpilogo.Posizione)));
                    }
                    if (destinoEpilogo != null) Porta(lucio, destinoEpilogo.Posizione);
                    return;
            }
        }

        static void VerificaRiquadriEpilogo(bool parti)
        {
            var compagnia = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(pezzo => pezzo.name == NomeCompagnia);
            compagniaOkEpilogo = compagnia != null && compagnia.gameObject.activeInHierarchy == parti;
            var gruppo = GameObject.Find(NomeFratelli);
            var attivi = 0;
            if (gruppo != null)
                foreach (var pezzo in gruppo.GetComponentsInChildren<Transform>(true))
                    if (pezzo.name.StartsWith("Cavallo ", StringComparison.Ordinal) && pezzo.gameObject.activeInHierarchy)
                        attivi++;
            cavalliAttiviEpilogo = attivi;
            cavalliOkEpilogo = attivi == (parti ? 2 : 1);
        }

        /// <summary>Alla porta se si parte (due cavalli lì vicino), sul tetto del casotto se si resta.</summary>
        static bool DestinoDoveDiceLaScelta(bool parti)
        {
            if (destinoEpilogo == null) return false;
            var dove = destinoEpilogo.Posizione;
            if (!parti) return dove.y > 1f && Vector3.Distance(dove, destinoInizialeEpilogo) < 3f;
            if (dove.y > 1f || Vector3.Distance(dove, destinoInizialeEpilogo) < 20f) return false;
            return fratelliEpilogo == null || Vector3.Distance(dove, fratelliEpilogo.position) < 6f;
        }

        /// <summary>E salta le battute, 1 o 2 sceglie; sull'obiettivo Parla si preme E sulla figura finché il dialogo parte.</summary>
        static void GuidaDialogoEpilogo(float t, GestoreMissione gestore, bool secondaScelta)
        {
            if (regista == null) regista = Object.FindAnyObjectByType<RegistaDialoghi>();
            if (regista != null && regista.InCorso)
            {
                dialogoVistoEpilogo = true;
                if (t < prossimoTastoEpilogo) return;
                prossimoTastoEpilogo = t + PassoTraBattute;
                var corrente = regista.Corrente;
                if (corrente.HasValue && corrente.Value.Scelte.Count > 0)
                {
                    if (!scegliEpilogo) return;
                    if (secondaScelta) premiDue = true;
                    else premiUno = true;
                }
                else premiE = true;
                return;
            }
            if (gestore.IndiceObiettivo != IndiceNerinaEpilogo || t < prossimoTastoEpilogo) return;
            prossimoTastoEpilogo = t + PassoTraBattute;
            premiE = true;
        }

        static string DialogoNerinaDelEpilogo(GestoreMissione gestore)
        {
            var obiettivi = gestore.Avanzamento.Missione.Obiettivi;
            return obiettivi != null && obiettivi.Count > IndiceNerinaEpilogo
                ? obiettivi[IndiceNerinaEpilogo].IdDialogo
                : "";
        }

        static void ControllaDialogoEpilogo(GestoreMissione gestore, string atteso, float t)
        {
            var inCorso = regista != null && regista.InCorso && regista.IdInCorso == atteso;
            dialogoGiustoEpilogo = dialogoGiustoEpilogo || inCorso ||
                                   string.Equals(DialogoNerinaDelEpilogo(gestore), atteso, StringComparison.Ordinal);
            if (t >= AttesaInizioEpilogo && !verificateEpilogo)
            {
                verificateEpilogo = true;
                righe.Add($"epilogo: dialogo atteso {atteso}, obiettivo \\\"{DialogoNerinaDelEpilogo(gestore)}\\\", " +
                          $"in corso {inCorso}");
            }
        }

        /// <summary>La seconda fase dopo il rientro: la missione deve riprendere dal primo obiettivo salvato.</summary>
        static void EseguiEpilogoSalvataggio(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            if (s.FaseDue)
            {
                PreparaEpilogo();
                if (indiceRipresoEpilogo < 0)
                {
                    indiceRipresoEpilogo = gestore.IndiceObiettivo;
                    VerificaRiquadriEpilogo(true);
                    righe.Add(string.Format(CultureInfo.InvariantCulture,
                        "t {0:0.00} dopo il rientro in Play: indice {1} obiettivo \\\"{2}\\\", salvataggio {3}",
                        t, gestore.IndiceObiettivo, gestore.TestoObiettivo, salvatoEpilogo));
                }
                EseguiEpilogoDueEsiti(t, lucio, gestore, true);
                return;
            }
            if (gestore.IndiceObiettivo >= IndiceNerinaEpilogo)
            {
                if (salvatoEpilogo) return;
                salvatoEpilogo = true;
                var file = new FileSalvataggio(FileSalvataggio.PercorsoPredefinito,
                    AssetGenerati.Configurazione<ConfigAttrezzi>("ConfigAttrezzi"));
                var letto = file.Carica(out var dati);
                var giusto = letto && dati != null && dati.MissioneId == IdEpilogo &&
                             dati.IndiceObiettivo == IndiceNerinaEpilogo;
                righe.Add(string.Format(CultureInfo.InvariantCulture,
                    "t {0:0.00} salvataggio al primo obiettivo: {1} (id {2}, indice {3}) in {4}", t, giusto,
                    letto && dati != null ? dati.MissioneId : "-", letto && dati != null ? dati.IndiceObiettivo : -1,
                    file.Percorso));
                if (!giusto)
                {
                    erroreEpilogo = "il salvataggio non è al primo obiettivo dell'epilogo";
                    return;
                }
                SessionState.SetBool(ChiaveSalvataggioOk, true);
                SessionState.SetString(ChiaveSalvataggioLetto, $"id {dati.MissioneId} indice {dati.IndiceObiettivo}");
                SessionState.SetInt(ChiaveFase, 2);
                ConcludiFase($"salvataggio {dati.MissioneId} all'obiettivo {dati.IndiceObiettivo}", true);
                return;
            }
            EseguiEpilogoDueEsiti(t, lucio, gestore, true);
        }

        /// <summary>
        /// La 7B giocata fino alla fine con i fatti preparati: senza caccia (alto) o con caccia e guardie abbattute (basso).
        /// A missione riuscita legge conto, battuta sull'HUD e, dopo la ricarica, il dialogo dell'epilogo.
        /// </summary>
        static void EseguiEpilogoConto(float t, ControlloreLucio lucio, GestoreMissione gestore, bool alto)
        {
            if (gestore.Avanzamento.Missione.Id == IdRitornoStatua)
            {
                if (!alto && !cacciaEpilogo)
                {
                    // L'obiettivo 0 si chiude al primo fotogramma: si torna lì con la guardia già in caccia, così il
                    // fatto cade davvero dentro l'obiettivo senza caccia.
                    var guardia = GuardiaDiProvaEpilogo(true);
                    if (guardia != null)
                    {
                        guardia.Richiama(lucio.transform.position);
                        cacciaEpilogo = gestore.Riprendi(IndicePiazzaStatua);
                        righe.Add(string.Format(CultureInfo.InvariantCulture,
                            "t {0:0.00} caccia preparata da {1}, rientro all'obiettivo {2}: {3}", t, guardia.name,
                            IndicePiazzaStatua, cacciaEpilogo));
                    }
                    if (!cacciaEpilogo) return;
                }
                if (!alto && cacciaEpilogo && !guardiaCadutaEpilogo && t >= 2.5f)
                {
                    guardiaCadutaEpilogo = true;
                    var guardia = GuardiaDiProvaEpilogo(true);
                    if (guardia != null)
                    {
                        guardia.AbbattiInSilenzio();
                        righe.Add(string.Format(CultureInfo.InvariantCulture,
                            "t {0:0.00} guardia abbattuta per il conto: {1}", t, guardia.name));
                    }
                }
                EseguiRitornoStatua(t, lucio, gestore);
                if (gestore.Stato == StatoMissione.Riuscita) LeggiContoEpilogo(t, gestore, alto);
                return;
            }
            ControllaDialogoEpilogo(gestore, alto ? RegoleEpilogo.DialogoAlto : RegoleEpilogo.DialogoBasso, t);
        }

        /// <summary>Il conto salvato dalla 7B, la battuta che Nerina deve dire e quella che l'HUD mostra.</summary>
        static void LeggiContoEpilogo(float t, GestoreMissione gestore, bool alto)
        {
            if (battutaLettaEpilogo) return;
            battutaLettaEpilogo = true;
            var dati = LeggiSalvataggioProva();
            valoreContoEpilogo = 0;
            if (dati?.Conto != null && dati.Conto.TryGetValue(IdRitornoStatua, out var momenti) && momenti != null)
                foreach (var valore in momenti.Values) valoreContoEpilogo += valore;
            abbattuteEpilogo = gestore.Fatti.GuardieAbbattuteNonBersaglio;
            battutaAttesaEpilogo = ContoNerina.BattutaDopo(RegoleContoProva(), IdRitornoStatua, valoreContoEpilogo,
                AssetGenerati.Configurazione<ConfigConto>("ConfigConto"));
            battutaHudEpilogo = TestoHud("sottotitolo", "");
            righe.Add(string.Format(CultureInfo.InvariantCulture,
                "t {0:0.00} conto 7B {1} (atteso {2}), guardie abbattute {3}, battuta HUD \\\"{4}\\\" (attesa \\\"{5}\\\")",
                t, valoreContoEpilogo, alto ? "positivo" : "negativo", abbattuteEpilogo, battutaHudEpilogo,
                battutaAttesaEpilogo));
        }

        /// <summary>Una guardia ancora in piedi, di preferenza non bersaglio della missione (quelle non pesano nel conto).</summary>
        static Guardia GuardiaDiProvaEpilogo(bool esclusaBersaglio)
        {
            return Guardia.Attive.FirstOrDefault(g => g != null && !g.Abbattuta &&
                (!esclusaBersaglio || !g.TryGetComponent<BersaglioGuardia>(out _)));
        }

        static DatiSalvataggio LeggiSalvataggioProva()
        {
            var file = new FileSalvataggio(FileSalvataggio.PercorsoPredefinito,
                AssetGenerati.Configurazione<ConfigAttrezzi>("ConfigAttrezzi"));
            return file.Carica(out var dati) ? dati : null;
        }

        static RegoleConto RegoleContoProva()
        {
            if (regoleContoProva != null) return regoleContoProva;
            var testo = AssetDatabase.LoadAssetAtPath<TextAsset>(CostruttoreMissioni.PercorsoConto)?.text
                        ?? throw new InvalidOperationException($"Manca {CostruttoreMissioni.PercorsoConto}.");
            var dialoghi = new Dictionary<string, Dialogo>(StringComparer.Ordinal);
            foreach (var file in MissioniRitorno.Dialoghi())
            {
                try
                {
                    var dialogo = LettoreDialoghi.Leggi(file.text);
                    if (dialogo != null && !string.IsNullOrWhiteSpace(dialogo.Id)) dialoghi[dialogo.Id] = dialogo;
                }
                catch (FormatException)
                {
                    // Un dialogo che non si legge è un problema del gioco, non di questa prova.
                }
            }
            regoleContoProva = LettoreConto.Leggi(testo, id => dialoghi.TryGetValue(id, out var trovato) ? trovato : null);
            return regoleContoProva;
        }

        static FinaliEpilogo FinaliProva()
        {
            if (finaliProva != null) return finaliProva;
            var testo = AssetDatabase.LoadAssetAtPath<TextAsset>(CostruttoreMissioni.PercorsoFinali)?.text
                        ?? throw new InvalidOperationException($"Manca {CostruttoreMissioni.PercorsoFinali}.");
            finaliProva = LettoreFinali.Leggi(testo);
            return finaliProva;
        }

        /// <summary>Aspetta che AvvioMissione, passato il tempo della battuta, apra i titoli; poi verifica e va al menu.</summary>
        static void AttendiTitoli(bool parti)
        {
            if (!string.IsNullOrEmpty(erroreEpilogo)) return;
            var coda = Object.FindAnyObjectByType<TitoliCoda>(FindObjectsInactive.Include);
            if (coda == null || !coda.InCorso) return;
            if (titoliApertiEpilogo) return;
            titoliApertiEpilogo = true;
            inizioTitoliReale = Time.realtimeSinceStartup;
            var atteso = RegoleEpilogo.TestoFinale(FinaliProva(), parti ? EsitoEpilogo.Parte : EsitoEpilogo.Resta,
                parti ? Giudizio.Alto : Giudizio.Basso);
            var radice = coda.GetComponent<UIDocument>()?.rootVisualElement;
            var finale = radice?.Q<Label>("testo-finale")?.text ?? "";
            // All'apertura il testo finale sta da solo: i crediti non sono ancora cominciati.
            var testoDaSolo = !coda.CreditiAperti;
            testoFinaleOkEpilogo = string.Equals(finale, atteso, StringComparison.Ordinal) && testoDaSolo;
            var scorrimento = radice?.Q("scorrimento-titoli");
            var scritte = scorrimento != null
                ? scorrimento.Children().OfType<Label>().Select(l => l.text).ToArray()
                : Array.Empty<string>();
            var attese = RigheCrediti().Select(riga => riga.Testo).ToArray();
            titoliOkEpilogo = attese.Length > 0 && scritte.SequenceEqual(attese);
            righe.Add(string.Format(CultureInfo.InvariantCulture,
                "titoli di coda: aperti True, testo finale {0} da solo {1}, righe {2}/{3}, primo \\\"{4}\\\"",
                testoFinaleOkEpilogo, testoDaSolo, scritte.Length, attese.Length, scritte.FirstOrDefault() ?? "-"));
            if (!titoliOkEpilogo || !testoFinaleOkEpilogo)
            {
                erroreEpilogo = $"titoli errati: testo finale {testoFinaleOkEpilogo} (\"{finale}\", da solo {testoDaSolo}), " +
                                $"righe {scritte.Length}/{attese.Length}";
                return;
            }
            SceneManager.sceneLoaded -= SuScenaMenuEpilogo;
            SceneManager.sceneLoaded += SuScenaMenuEpilogo;
            coda.Chiudi();
            righe.Add("titoli chiusi: la scena MenuPrincipale sta caricando");
        }

        static IReadOnlyList<RigaTitoli> RigheCrediti()
        {
            var crediti = AssetDatabase.LoadAssetAtPath<TextAsset>(CostruttoreTitoli.PercorsoCrediti);
            return TitoliDiCoda.Righe(crediti != null ? crediti.text : "");
        }

        static void SuScenaMenuEpilogo(Scene scena, LoadSceneMode modo)
        {
            if (!titoliApertiEpilogo || scena.name != AvvioMissione.ScenaMenu) return;
            SceneManager.sceneLoaded -= SuScenaMenuEpilogo;
            menuCaricatoEpilogo = true;
            Concludi(EsitoEpilogoOk(), $"scena {scena.name} caricata dopo i titoli; {MessaggioEpilogo()}");
        }

        static bool EsitoEpilogoOk() =>
            titoliApertiEpilogo && titoliOkEpilogo && testoFinaleOkEpilogo && dialogoGiustoEpilogo && compagniaOkEpilogo &&
            cavalliOkEpilogo && destinoOkEpilogo;

        static string MessaggioEpilogo() =>
            $"Compagnia {compagniaOkEpilogo}, cavalli {cavalliAttiviEpilogo}, destino {destinoOkEpilogo}, " +
            $"dialogo {dialogoGiustoEpilogo}, testo finale {testoFinaleOkEpilogo}, righe {titoliOkEpilogo}";

        static bool FineEpilogo(string prova, float t, GestoreMissione gestore, out bool ok, out string messaggio)
        {
            ok = false;
            messaggio = "";
            if (!string.IsNullOrEmpty(erroreEpilogo))
            {
                messaggio = erroreEpilogo;
                return true;
            }
            if (prova == EpilogoParti || prova == EpilogoResta)
            {
                var parti = prova == EpilogoParti;
                ok = gestore.Stato == StatoMissione.Riuscita && EsitoEpilogoOk() && menuCaricatoEpilogo;
                messaggio = $"missione {gestore.Stato}, menu {menuCaricatoEpilogo}; {MessaggioEpilogo()}";
                if (gestore.Stato == StatoMissione.Fallita)
                {
                    messaggio = $"missione fallita: {gestore.Motivo}";
                    return true;
                }
                return menuCaricatoEpilogo || t >= Programmi[prova].Durata;
            }
            if (prova == EpilogoSalvataggio)
            {
                ok = s.FaseDue && indiceRipresoEpilogo == IndiceNerinaEpilogo && gestore.Stato == StatoMissione.Riuscita &&
                     dialogoGiustoEpilogo && destinoOkEpilogo;
                messaggio = $"fase due {s.FaseDue}, indice ripreso {indiceRipresoEpilogo}, missione {gestore.Stato}, " +
                            $"dialogo {dialogoGiustoEpilogo}, destino {destinoOkEpilogo}";
                return s.FaseDue && gestore.Stato != StatoMissione.InCorso || t >= Programmi[prova].Durata;
            }
            if (prova == EpilogoFoto)
            {
                ok = fotoEpilogo >= FotoEpilogoTotali && gestore.Stato == StatoMissione.Riuscita && titoliApertiEpilogo;
                messaggio = $"foto {fotoEpilogo}/{FotoEpilogoTotali}, missione {gestore.Stato}, titoli {titoliApertiEpilogo}";
                return ok || t >= Programmi[prova].Durata;
            }
            var alto = prova == EpilogoContoAlto;
            var idEpilogo = gestore.Avanzamento.Missione.Id == IdEpilogo;
            ok = idEpilogo && dialogoGiustoEpilogo && battutaLettaEpilogo && battutaHudEpilogo == battutaAttesaEpilogo &&
                 (alto ? valoreContoEpilogo > 0 : valoreContoEpilogo < 0) &&
                 (!alto || abbattuteEpilogo == 0) && (alto || abbattuteEpilogo > 0);
            messaggio = $"missione {gestore.Avanzamento.Missione.Id}, conto {valoreContoEpilogo}, abbattute {abbattuteEpilogo}, " +
                        $"battuta HUD \\\"{battutaHudEpilogo}\\\" attesa \\\"{battutaAttesaEpilogo}\\\", dialogo epilogo {dialogoGiustoEpilogo}";
            return idEpilogo && dialogoGiustoEpilogo && battutaLettaEpilogo || t >= Programmi[prova].Durata;
        }

        // Le foto stanno a parte, in ProvaMissione.EpilogoFoto.cs.
        static int fotoEpilogo;
        static float tempoFotoEpilogo = -1f;
        static float inizioFotoEpilogo = -1f;
        static int fotogrammaInizioFotoEpilogo;
        static bool fotoPreparataEpilogo;
        const int FotoEpilogoTotali = 6;
    }
}
