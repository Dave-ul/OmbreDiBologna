using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Le foto dell'epilogo per la prova <c>epilogo-foto</c>: la partenza con le insegne del duca, le vasche con Nerina e la
    /// Compagnia (conto alto), la battuta della scelta sull'HUD, la porta con i cavalli, il testo finale e i titoli di coda.
    /// Le foto 01, 02 e 04 usano una camera messa a mano (davanti a Lucio, di là dalle vasche, dentro la porta), perché da
    /// dietro le spalle di Lucio si finisce dentro il muro o nel buio.
    /// </summary>
    public static partial class ProvaMissione
    {
        /// <summary>La prima foto aspetta che la scena e il pannello abbiano disegnato (la 01 usciva bianca).</summary>
        const float AttesaInizialeFotoEpilogo = 1.8f;
        const float AttesaFotoEpilogo = 0.5f;
        const float DistanzaFotoPartenza = 5f;
        const float ScostamentoFotoPartenza = 3f;
        const float AltezzaOcchiFotoEpilogo = 2.4f;
        const float DistanzaFotoVasche = 8f;
        const float DistanzaFotoPorta = 8f;
        const int FotogrammiMinimiFotoEpilogo = 8;

        static bool orarioFotoEpilogo;
        static bool pannelloTitoliEpilogo;
        static TitoliCoda codaTitoliEpilogo;
        static float secondiTestoFinaleEpilogo = FasiTitoli.SecondiTestoPredefiniti;
        static float dissolvenzaTestoFinaleEpilogo = FasiTitoli.DissolvenzaPredefinita;

        static void EseguiEpilogoFoto(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            if (!orarioFotoEpilogo)
            {
                orarioFotoEpilogo = true;
                inizioFotoEpilogo = t;
                fotogrammaInizioFotoEpilogo = Time.frameCount;
                return;
            }
            if (fotoEpilogo == 0)
            {
                if (Time.time - inizioFotoEpilogo < AttesaInizialeFotoEpilogo ||
                    Time.frameCount - fotogrammaInizioFotoEpilogo < FotogrammiMinimiFotoEpilogo) return;
                ScattaPartenzaEpilogo(lucio);
                fotoEpilogo++;
                tempoFotoEpilogo = t;
                return;
            }
            if (fotoEpilogo == 1)
            {
                if (!fotoPreparataEpilogo)
                {
                    Porta(lucio, AppoggioEpilogo());
                    if (nerinaEpilogo != null)
                    {
                        var imbardata = Imbardata(lucio.transform.position, nerinaEpilogo.Posizione);
                        lucio.Gira(imbardata);
                        if (lucio.Telecamera != null) lucio.Telecamera.Orienta(imbardata);
                    }
                    RinfrescaHudFoto();
                    fotoPreparataEpilogo = true;
                    tempoFotoEpilogo = t;
                    return;
                }
                if (t - tempoFotoEpilogo < AttesaInizioEpilogo) return;
                ScattaVascheEpilogo();
                fotoEpilogo++;
                fotoPreparataEpilogo = false;
                tempoFotoEpilogo = t;
                return;
            }
            if (fotoEpilogo == 2)
            {
                // La scelta resta ferma finché la foto dell'HUD non è scattata.
                scegliEpilogo = false;
                GuidaDialogoEpilogo(t, gestore, false);
                if (gestore.IndiceObiettivo == IndiceVascheEpilogo)
                {
                    Porta(lucio, AppoggioEpilogo());
                    return;
                }
                var scelte = regista != null && regista.InCorso && regista.Corrente.HasValue &&
                             regista.Corrente.Value.Scelte.Count > 0;
                if (!scelte) return;
                if (!fotoPreparataEpilogo)
                {
                    fotoPreparataEpilogo = true;
                    tempoFotoEpilogo = t;
                    return;
                }
                if (t - tempoFotoEpilogo < AttesaFotoEpilogo) return;
                ScattaFotoEpilogo("epilogo-03-scelta-hud", 3);
                scegliEpilogo = true;
                premiUno = true;
                fotoEpilogo++;
                fotoPreparataEpilogo = false;
                tempoFotoEpilogo = t;
                return;
            }
            if (fotoEpilogo == 3)
            {
                if (!fotoPreparataEpilogo)
                {
                    if (destinoEpilogo == null) return;
                    if (!destinoOkEpilogo) destinoOkEpilogo = DestinoDoveDiceLaScelta(true);
                    if (!destinoOkEpilogo) return;
                    var verso = fratelliEpilogo != null
                        ? Piatto(fratelliEpilogo.position - destinoEpilogo.Posizione)
                        : Vector3.forward;
                    var piedi = destinoEpilogo.Posizione + verso * 4f;
                    Porta(lucio, new Vector3(piedi.x, destinoEpilogo.Posizione.y, piedi.z),
                        Imbardata(piedi, fratelliEpilogo != null ? fratelliEpilogo.position : destinoEpilogo.Posizione));
                    RinfrescaHudFoto();
                    fotoPreparataEpilogo = true;
                    tempoFotoEpilogo = t;
                    return;
                }
                if (t - tempoFotoEpilogo < AttesaFotoEpilogo) return;
                ScattaPortaEpilogo(lucio);
                Porta(lucio, destinoEpilogo.Posizione);
                fotoEpilogo++;
                fotoPreparataEpilogo = false;
                tempoFotoEpilogo = t;
                return;
            }
            if (fotoEpilogo == 4)
            {
                var coda = Object.FindAnyObjectByType<TitoliCoda>(FindObjectsInactive.Include);
                if (coda == null || !coda.InCorso) return;
                if (!fotoPreparataEpilogo)
                {
                    titoliApertiEpilogo = true;
                    inizioTitoliReale = Time.realtimeSinceStartup;
                    codaTitoliEpilogo = coda;
                    secondiTestoFinaleEpilogo = coda.SecondiTestoFinale;
                    dissolvenzaTestoFinaleEpilogo = coda.DissolvenzaTestoFinale;
                    // Il testo finale e i crediti stanno in un altro UIDocument: la foto dell'HUD non li vedrebbe.
                    var documento = coda.GetComponent<UIDocument>();
                    var hud = Object.FindAnyObjectByType<HudLucio>()?.GetComponent<UIDocument>();
                    righe.Add($"titoli: documento {(documento != null ? documento.name : "-")}, pannello " +
                              $"{(documento != null && documento.panelSettings != null ? documento.panelSettings.name : "-")}, " +
                              $"hud {(hud != null && hud.panelSettings != null ? hud.panelSettings.name : "-")}");
                    if (!pannelloTitoliEpilogo && documento != null)
                    {
                        pannelloTitoliEpilogo = true;
                        ProvaGuardie.ChiudiHudProva();
                        ProvaGuardie.PreparaHudProva(documento);
                    }
                    RinfrescaHudFoto();
                    fotoPreparataEpilogo = true;
                    tempoFotoEpilogo = Time.realtimeSinceStartup;
                    return;
                }
                // La foto del testo finale si prende a dissolvenza finita, non a metà entrata.
                if (Time.realtimeSinceStartup - tempoFotoEpilogo <
                    Mathf.Max(AttesaFotoEpilogo, dissolvenzaTestoFinaleEpilogo + 0.1f)) return;
                if (coda.CreditiAperti) return;
                ScattaFotoEpilogo("epilogo-05-testo-finale", 5);
                fotoEpilogo++;
                fotoPreparataEpilogo = false;
                tempoFotoEpilogo = Time.realtimeSinceStartup;
                return;
            }
            if (fotoEpilogo == 5)
            {
                if (Time.realtimeSinceStartup - inizioTitoliReale <
                    secondiTestoFinaleEpilogo + AttesaScorrimentoTitoli) return;
                // Solo quando il testo finale è sparito e i crediti sono davvero in movimento.
                if (codaTitoliEpilogo == null || !codaTitoliEpilogo.CreditiAperti) return;
                ScattaFotoEpilogo("epilogo-06-titoli-coda", 6);
                fotoEpilogo++;
                return;
            }
        }

        /// <summary>Lucio di faccia con le due insegne del duca dietro di lui, dalla parte della strada.</summary>
        static void ScattaPartenzaEpilogo(ControlloreLucio lucio)
        {
            var piedi = lucio.transform.position;
            var verso = nerinaEpilogo != null ? Piatto(nerinaEpilogo.Posizione - piedi) : Vector3.forward;
            if (verso.sqrMagnitude < 1e-4f) verso = Vector3.forward;
            var destra = Vector3.Cross(Vector3.up, verso).normalized;
            var occhi = piedi + verso * DistanzaFotoPartenza + destra * ScostamentoFotoPartenza + Vector3.up * 2.2f;
            var mira = piedi + Vector3.up * 1.1f;
            righe.Add(string.Format(CultureInfo.InvariantCulture,
                "foto epilogo-01-partenza: camera {0}, Lucio {1}, Nerina {2}", F(occhi), F(piedi),
                nerinaEpilogo != null ? F(nerinaEpilogo.Posizione) : "-"));
            ScattaDaCameraEpilogo("epilogo-01-partenza", 1, occhi, mira);
        }

        /// <summary>Nerina e la Compagnia sulla riva, con le vasche dietro, dalla parte della terra.</summary>
        static void ScattaVascheEpilogo()
        {
            if (nerinaEpilogo == null)
            {
                ScattaFotoEpilogo("epilogo-02-vasche-compagnia", 2);
                return;
            }
            var nerina = nerinaEpilogo.Posizione;
            var versoVasche = vascheEpilogo != null ? Piatto(vascheEpilogo.Posizione - nerina) : Vector3.forward;
            if (versoVasche.sqrMagnitude < 1e-4f) versoVasche = Vector3.forward;
            var occhi = nerina - versoVasche * DistanzaFotoVasche + Vector3.up * AltezzaOcchiFotoEpilogo;
            var mira = nerina + Vector3.up * 1f;
            righe.Add($"foto epilogo-02-vasche-compagnia: camera {F(occhi)}, Nerina {F(nerina)}, vasche " +
                      $"{(vascheEpilogo != null ? F(vascheEpilogo.Posizione) : "-")}");
            ScattaDaCameraEpilogo("epilogo-02-vasche-compagnia", 2, occhi, mira);
        }

        /// <summary>La porta con i fratelli e i cavalli, da dentro la città.</summary>
        static void ScattaPortaEpilogo(ControlloreLucio lucio)
        {
            var centro = fratelliEpilogo != null ? fratelliEpilogo.position : destinoEpilogo.Posizione;
            var verso = destinoEpilogo != null ? Piatto(destinoEpilogo.Posizione - centro) : Vector3.forward;
            if (verso.sqrMagnitude < 1e-4f) verso = Vector3.forward;
            var occhi = centro + verso * DistanzaFotoPorta + Vector3.up * 2.2f;
            var mira = centro + Vector3.up * 1.2f;
            righe.Add($"foto epilogo-04-porta-cavalli: camera {F(occhi)}, fratelli {F(centro)}, Lucio {F(lucio.transform.position)}");
            ScattaDaCameraEpilogo("epilogo-04-porta-cavalli", 4, occhi, mira);
        }

        static void ScattaDaCameraEpilogo(string nome, int numero, Vector3 occhi, Vector3 mira)
        {
            var camera = CameraDiFotoRitorno(occhi, mira, 55f);
            righe.Add(ProvaGuardie.FotografiaHudDaCamera(nome, numero, camera));
            Object.Destroy(camera.gameObject);
        }

        static void ScattaFotoEpilogo(string nome, int numero)
        {
            var hud = Object.FindAnyObjectByType<HudLucio>();
            righe.Add($"hud missione: {(hud != null ? hud.MissioneMostrata : "assente")} | " +
                      $"disegnato {(hud != null ? hud.MissioneDisegnata : "assente")}");
            righe.Add(ProvaGuardie.FotografiaHudProva(nome, numero));
        }
    }
}
