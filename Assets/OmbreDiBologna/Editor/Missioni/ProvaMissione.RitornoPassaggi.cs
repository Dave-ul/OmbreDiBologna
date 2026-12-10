using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Il salvataggio e i due passaggi della missione 7 (missione 6 → 7A, 7A → 7B), più l'esito di tutte le prove
    /// <c>ritorno-*</c>: sta qui perché rilegge il file e conta le fasi delle ricariche.
    /// </summary>
    public static partial class ProvaMissione
    {
        /// <summary>La scena si ricarica a metà Play: si legge il salvataggio vero e si riprende dall'obiettivo dei ponteggi.</summary>
        static void EseguiRitornoSalvataggio(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            if (faseRitorno)
            {
                // La scena ricaricata ha riferimenti nuovi: senza ripreparare, caduta e piazza restano null.
                if (scenaRicaricataRitorno)
                {
                    DopoIlPassaggioRitorno();
                    scenaRicaricataRitorno = false;
                }
                PreparaRitorno(lucio);
                if (indiceRipresoRitorno < 0)
                {
                    indiceRipresoRitorno = gestore.IndiceObiettivo;
                    righe.Add(string.Format(CultureInfo.InvariantCulture,
                        "t {0:0.00} ripresa dal salvataggio all'obiettivo {1} (\"{2}\")", t, gestore.IndiceObiettivo,
                        gestore.TestoObiettivo));
                }
                EseguiRitornoStatua(t, lucio, gestore);
                return;
            }
            EseguiRitornoStatua(t, lucio, gestore);
            if (gestore.IndiceObiettivo != IndicePonteggi) return;
            // L'obiettivo appena cominciato ha già scritto missione e indice nel file: si ricarica la scena come dal menu.
            var file = new FileSalvataggio(FileSalvataggio.PercorsoPredefinito,
                AssetGenerati.Configurazione<ConfigAttrezzi>("ConfigAttrezzi"));
            var letto = file.Carica(out var dati);
            var giusto = letto && dati != null && dati.MissioneId == IdRitornoStatua && dati.IndiceObiettivo == IndicePonteggi;
            righe.Add(string.Format(CultureInfo.InvariantCulture,
                "t {0:0.00} salvataggio all'obiettivo {1}: {2} ({3})", t, IndicePonteggi, giusto, file.Percorso));
            if (!giusto) return;
            faseRitorno = true;
            scenaRicaricataRitorno = true;
            avvioPrimaPassaggioRitorno = Object.FindAnyObjectByType<AvvioMissione>()?.GetInstanceID() ?? 0;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        /// <summary>Dalla missione 6 riuscita alla 7A, poi dalla 7A riuscita alla 7B: due ricariche vere della scena.</summary>
        static void EseguiRitornoPassaggio(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            var avvio = Object.FindAnyObjectByType<AvvioMissione>();
            switch (fasePassaggioRitorno)
            {
                case 0:
                    EseguiTorraniFurtiva(t, lucio, gestore);
                    if (gestore.Stato != StatoMissione.Riuscita) return;
                    fasePassaggioRitorno = 1;
                    avvioPrimaPassaggioRitorno = avvio != null ? avvio.GetInstanceID() : 0;
                    righe.Add(string.Format(CultureInfo.InvariantCulture, "t {0:0.00} missione 6 riuscita: aspetto la 7A", t));
                    return;
                case 1:
                    if (avvio == null || avvio.GetInstanceID() == avvioPrimaPassaggioRitorno) return;
                    idRipresoPassaggioRitorno = avvio.Id;
                    passaggioARoccaRitorno = avvio.Id == IdRitornoRocca;
                    DopoIlPassaggioRitorno();
                    fasePassaggioRitorno = 2;
                    righe.Add(string.Format(CultureInfo.InvariantCulture,
                        "t {0:0.00} dopo il passaggio dalla 6: missione {1} alle {2:0.0}", t, avvio.Id,
                        Object.FindAnyObjectByType<CicloGiornoNotte>()?.Ora ?? -1f));
                    return;
                case 2:
                    EseguiRitornoRocca(t, lucio, gestore);
                    if (gestore.Stato != StatoMissione.Riuscita) return;
                    fasePassaggioRitorno = 3;
                    avvioPrimaPassaggioRitorno = avvio != null ? avvio.GetInstanceID() : 0;
                    righe.Add(string.Format(CultureInfo.InvariantCulture, "t {0:0.00} missione 7A riuscita: aspetto la 7B", t));
                    return;
                case 3:
                    if (avvio == null || avvio.GetInstanceID() == avvioPrimaPassaggioRitorno) return;
                    idRipresoPassaggioRitorno = avvio.Id;
                    DopoIlPassaggioRitorno();
                    fasePassaggioRitorno = 4;
                    righe.Add(string.Format(CultureInfo.InvariantCulture,
                        "t {0:0.00} dopo il passaggio dalla 7A: missione {1}, salvataggio {2}", t, avvio.Id,
                        SalvatoA(IdRitornoStatua, 0)));
                    return;
            }
        }

        static bool SalvatoA(string id, int indice)
        {
            var file = new FileSalvataggio(FileSalvataggio.PercorsoPredefinito,
                AssetGenerati.Configurazione<ConfigAttrezzi>("ConfigAttrezzi"));
            return file.Carica(out var dati) && dati != null && dati.MissioneId == id && dati.IndiceObiettivo == indice;
        }

        /// <summary>
        /// Il file è già passato alla missione dopo: l'indice può essere già 1 se il primo obiettivo si chiude appena la scena
        /// ricaricata parte (la piazza della 7B sta addosso alla partenza di Lucio).
        /// </summary>
        static bool SalvatoMissione(string id)
        {
            var file = new FileSalvataggio(FileSalvataggio.PercorsoPredefinito,
                AssetGenerati.Configurazione<ConfigAttrezzi>("ConfigAttrezzi"));
            return file.Carica(out var dati) && dati != null && dati.MissioneId == id && dati.IndiceObiettivo <= 1;
        }

        static bool FineRitorno(string prova, float t, GestoreMissione gestore, out bool ok, out string messaggio)
        {
            ok = false;
            messaggio = "";
            var durata = Programmi[prova].Durata;
            if (prova == RitornoRocca)
            {
                if (gestore.Stato == StatoMissione.Fallita)
                {
                    messaggio = $"missione fallita per {gestore.Motivo} all'obiettivo {gestore.IndiceObiettivo}";
                    return true;
                }
                var salvato = SalvatoMissione(IdRitornoStatua);
                ok = vittoriaRoccaRitorno && duelloVintoRitorno && parateRitorno > 0 && furtiviRitorno == 0 && salvato;
                messaggio = $"missione riuscita {vittoriaRoccaRitorno}, duello vinto {duelloVintoRitorno}, " +
                            $"parate {parateRitorno}, furtivi {furtiviRitorno}, salvataggio 7B {salvato}";
                return ok || t >= durata;
            }
            if (prova == RitornoFurtivoRifiutato)
            {
                ok = furtivoRifiutatoRitorno && attaccoGuardiaRitorno && !(ferracane != null && ferracane.Abbattuto);
                messaggio = $"furtivo rifiutato {furtivoRifiutatoRitorno}, attacco di una guardia {attaccoGuardiaRitorno}, " +
                            $"Ferracane in piedi {ferracane != null && !ferracane.Abbattuto}";
                return gestore.Stato != StatoMissione.InCorso || ok || t >= durata;
            }
            if (prova == RitornoSconfitta)
            {
                ok = gestore.Stato == StatoMissione.Fallita && gestore.Motivo == CondizioneFallimento.LucioSconfitto;
                messaggio = $"missione {gestore.Stato}, motivo {gestore.Motivo}";
                return gestore.Stato != StatoMissione.InCorso || t >= durata;
            }
            if (prova == RitornoStatua)
            {
                ok = gestore.Stato == StatoMissione.Riuscita && cadutaAvviataRitorno && impattoRitorno &&
                     popolaniViciniRitorno == 0 && salitaFattaRitorno && torraniCadutoRitorno;
                messaggio = $"missione {gestore.Stato}, caduta {cadutaAvviataRitorno}, impatto {impattoRitorno}, " +
                            $"popolani vicini alla caduta {popolaniViciniRitorno}, salita {salitaFattaRitorno}, " +
                            $"Torrani {torraniCadutoRitorno}";
                return gestore.Stato != StatoMissione.InCorso || t >= durata;
            }
            if (prova == RitornoSalvataggio)
            {
                ok = faseRitorno && indiceRipresoRitorno == IndicePonteggi && salitaFattaRitorno &&
                     gestore.Stato == StatoMissione.Riuscita;
                messaggio = $"fase due {faseRitorno}, ripreso all'obiettivo {indiceRipresoRitorno}, " +
                            $"salita {salitaFattaRitorno}, missione {gestore.Stato}";
                return faseRitorno && (gestore.Stato != StatoMissione.InCorso || ok) || t >= durata;
            }
            if (prova == PassaggioRitorno)
            {
                var salvato = SalvatoMissione(IdRitornoStatua);
                ok = fasePassaggioRitorno == 4 && passaggioARoccaRitorno && idRipresoPassaggioRitorno == IdRitornoStatua &&
                     salvato;
                messaggio = $"fase {fasePassaggioRitorno}, dalla 6 alla 7A {passaggioARoccaRitorno}, " +
                            $"id ripreso {idRipresoPassaggioRitorno}, salvataggio 7B indice 0 {salvato}";
                return fasePassaggioRitorno == 4 || t >= durata;
            }
            ok = fotoRitorno >= FotoRitornoTotali && passaggioFotoRitorno;
            messaggio = $"foto fatte {fotoRitorno}/{FotoRitornoTotali}, 7B accesa {passaggioFotoRitorno}";
            return ok || t >= durata;
        }
    }
}
