using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Il controllo del passo 7.1 C sulla prova missione-bando: a missione riuscita l'HUD, dopo la battuta del conto di
    /// Nerina, mostra la riga "Oggi puoi vedere ..." del luogo principale (Piazza Maggiore), e <see cref="AvvioMissione"/>
    /// aspetta quella riga prima di ricaricare la scena sulla missione successiva. Sta qui e non in ProvaMissione.cs, che è
    /// già lungo: la prova lo chiama ogni fotogramma e legge il risultato per il suo ESITO.
    /// </summary>
    public static partial class ProvaMissione
    {
        /// <summary>La riga del taccuino comincia così, come la scrive <see cref="TaccuinoLucio"/>.</summary>
        const string InizioRigaOggi = "Oggi puoi vedere";
        /// <summary>Quanto può essere scesa l'attesa nel fotogramma stesso della vittoria, prima di leggerla.</summary>
        const float TolleranzaAttesa = 0.6f;

        static bool rigaOggiVista;
        static bool rigaOggiDopoLaBattuta;
        static bool rigaOggiAttesaOk;
        static bool rigaOggiTestoOk;
        static float rigaOggiVittoriaA = -1f;
        static float rigaOggiSecondiDaVittoria = -1f;
        static float rigaOggiSecondiRiga = -1f;
        static float rigaOggiSecondiRiuscita = -1f;
        static float rigaOggiAttesaAllaVittoria = -1f;
        static bool rigaOggiBattutaAllaVittoria;
        static string rigaOggiTesto = "";
        static bool rigaOggiFoto;

        static void AzzeraRigaOggi()
        {
            rigaOggiVista = false;
            rigaOggiDopoLaBattuta = false;
            rigaOggiAttesaOk = false;
            rigaOggiTestoOk = false;
            rigaOggiVittoriaA = -1f;
            rigaOggiSecondiDaVittoria = -1f;
            rigaOggiSecondiRiga = -1f;
            rigaOggiSecondiRiuscita = -1f;
            rigaOggiAttesaAllaVittoria = -1f;
            rigaOggiBattutaAllaVittoria = false;
            rigaOggiTesto = "";
            rigaOggiFoto = false;
        }

        static bool RigaOggiVista => rigaOggiVista;

        static string RiepilogoRigaOggi() =>
            $"riga \"Oggi puoi vedere\" vista {rigaOggiVista}, dopo la battuta {rigaOggiDopoLaBattuta}, " +
            $"testo giusto {rigaOggiTestoOk}, attesa {rigaOggiAttesaOk} " +
            $"({rigaOggiAttesaAllaVittoria:0.0} s contro {rigaOggiSecondiRiuscita:0.0} s, riga {rigaOggiSecondiRiga:0.0} s, " +
            $"vista a {rigaOggiSecondiDaVittoria:0.0} s dalla vittoria) \"{rigaOggiTesto}\"";

        /// <summary>
        /// Ogni fotogramma della prova del bando: alla vittoria prende l'attesa che <see cref="AvvioMissione"/> ha in mano e
        /// la battuta del conto, poi aspetta la riga del taccuino e controlla che arrivi dopo la battuta, col testo giusto e
        /// prima del ricaricamento. Scatta la foto dell'HUD appena la riga si vede.
        /// </summary>
        static void OsservaRigaOggi(float t, GestoreMissione gestore)
        {
            if (gestore == null || gestore.Stato != StatoMissione.Riuscita) return;
            var hud = Object.FindAnyObjectByType<HudLucio>();
            var taccuino = Object.FindAnyObjectByType<TaccuinoLucio>();
            if (hud == null || taccuino == null) return;
            if (rigaOggiVittoriaA < 0f)
            {
                rigaOggiVittoriaA = t;
                rigaOggiBattutaAllaVittoria = hud.BattutaVisibile;
                rigaOggiSecondiRiga = taccuino.SecondiRigaOggi;
                rigaOggiSecondiRiuscita = gestore.SecondiRiuscita;
                var avvio = Object.FindAnyObjectByType<AvvioMissione>();
                rigaOggiAttesaAllaVittoria = avvio != null ? avvio.AttesaPassaggio : -1f;
                righe.Add($"t {t:0.00} bando riuscito: battuta del conto visibile {rigaOggiBattutaAllaVittoria}, " +
                          $"attesa della ricarica {rigaOggiAttesaAllaVittoria:0.0} s, secondi della riuscita " +
                          $"{rigaOggiSecondiRiuscita:0.0} s, riga del taccuino {rigaOggiSecondiRiga:0.0} s");
            }
            if (rigaOggiVista) return;
            var avviso = hud.AvvisoVisibile ? hud.AvvisoInMostra ?? "" : "";
            if (!avviso.StartsWith(InizioRigaOggi, StringComparison.Ordinal)) return;
            var attesa = taccuino.RigaOggi(IdMissione);
            rigaOggiTesto = avviso;
            rigaOggiTestoOk = !string.IsNullOrEmpty(attesa) && avviso.Contains(attesa, StringComparison.Ordinal);
            // La battuta è sparita quando arriva la riga: la riga viene dopo, non al posto suo.
            rigaOggiDopoLaBattuta = rigaOggiBattutaAllaVittoria && !hud.BattutaVisibile;
            rigaOggiSecondiDaVittoria = t - rigaOggiVittoriaA;
            rigaOggiAttesaOk = rigaOggiAttesaAllaVittoria >= rigaOggiSecondiRiuscita - TolleranzaAttesa &&
                               rigaOggiSecondiRiuscita >= rigaOggiSecondiRiga &&
                               rigaOggiSecondiDaVittoria < rigaOggiSecondiRiuscita &&
                               SceneManager.GetActiveScene().name == "Bologna1506";
            rigaOggiVista = true;
            righe.Add($"t {t:0.00} riga del taccuino: \"{rigaOggiTesto}\", {rigaOggiSecondiDaVittoria:0.0} s dopo la " +
                      $"vittoria, scena {SceneManager.GetActiveScene().name}, attesa della ricarica {rigaOggiAttesaAllaVittoria:0.0} s");
            if (!rigaOggiFoto)
            {
                rigaOggiFoto = true;
                righe.Add(ProvaGuardie.FotografiaHudProva(Bando, 2));
            }
        }
    }
}
