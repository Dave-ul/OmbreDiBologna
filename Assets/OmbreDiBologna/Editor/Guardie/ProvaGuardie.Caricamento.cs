using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// La prova del passo 8.2 C: la schermata di caricamento in gioco. Apre il menu, sceglie il primo capitolo con
    /// <see cref="MenuPrincipale.ScegliCapitolo"/> (la stessa strada del pulsante "Nuova partita", che finisce in
    /// <see cref="SchermataCaricamento.Carica"/>) e a ogni passo scrive la scena attiva, l'oggetto "Caricamento" portato
    /// dietro, il display del velo, la larghezza della barra e il testo. Con <c>-foto</c> scatta una foto mentre il velo si
    /// vede e una a Bologna 1506 pronta: il velo è un <see cref="UIDocument"/> col pannello comune, quindi compare
    /// nell'immagine dell'interfaccia. L'esito è ok se il velo si è visto, la barra è cresciuta, alla fine la scena attiva è
    /// Bologna 1506, il velo non c'è più e Lucio esiste.
    /// </summary>
    public static partial class ProvaGuardie
    {
        const string CasoCaricamento = "caricamento";

        static bool caricamentoVeloVisto;
        static bool caricamentoBarraCresciuta;
        static bool caricamentoScenaFinaleOk;
        static bool caricamentoVeloSparito;
        static bool caricamentoLucioOk;
        static bool caricamentoFinaleFatto;
        static bool caricamentoFotoVeloFatta;
        static float caricamentoBarraPrecedente = -1f;
        static string caricamentoFotoPendente;
        static string caricamentoDettaglio = "";

        static void AggiungiProgrammiCaricamento()
        {
            Programmi[CasoCaricamento] = new Prova { Durata = 22f, Caso = CasoCaricamento, Scena = PercorsoMenu };
        }

        static void PreparaCaricamento()
        {
            menuCaso = Object.FindAnyObjectByType<MenuPrincipale>();
            PreparaHudProva(menuCaso != null ? menuCaso.GetComponent<UIDocument>() : null);
            Directory.CreateDirectory(PercorsiDati.Cartella);
            caricamentoVeloVisto = false;
            caricamentoBarraCresciuta = false;
            caricamentoScenaFinaleOk = false;
            caricamentoVeloSparito = false;
            caricamentoLucioOk = false;
            caricamentoFinaleFatto = false;
            caricamentoFotoVeloFatta = false;
            caricamentoBarraPrecedente = -1f;
            caricamentoFotoPendente = null;
            caricamentoDettaglio = "";
            Segna($"caricamento: cartella dati {PercorsiDati.Cartella}, scena {SceneManager.GetActiveScene().name}, " +
                  $"foto {(HaCartellaFoto ? CartellaFoto : "spente, si passa -foto per averle")}");
            Pianifica(0.3f, () => PassoCaricamento("menu prima della partita", 0.3f));
            Pianifica(0.6f, () =>
            {
                if (menuCaso == null)
                {
                    caricamentoDettaglio += "menu assente; ";
                    return;
                }
                menuCaso.ScegliCapitolo(MissioniDelGioco.IdIlBando);
                Segna($"caricamento: ScegliCapitolo({MissioniDelGioco.IdIlBando}) -> richiesta {AvvioMissione.Richiesta}");
            });
            // Bologna 1506 è grande: i passi arrivano fino a 16 s, e a ogni passo si guarda il velo.
            for (var t = 0.9f; t <= 16.1f; t += 0.5f)
            {
                var quando = t;
                Pianifica(quando, () => PassoCaricamento($"passo {quando:0.0} s", quando));
            }
        }

        /// <summary>Un passo: legge lo stato del velo, aggiorna i riscontri e scatta la foto rimasta in attesa.</summary>
        static void PassoCaricamento(string nome, float t)
        {
            var lettura = LeggiCaricamento();
            var scena = SceneManager.GetActiveScene().name;
            var lucio = Object.FindAnyObjectByType<ControlloreLucio>();
            if (lettura.VeloVisibile) caricamentoVeloVisto = true;
            AggiornaBarraCaricamento(lettura.Barra);
            Segna($"{nome}: scena {scena}, l'oggetto \"Caricamento\" {(lettura.Oggetto ? "c'è" : "non c'è")}" +
                  $" (scena dell'oggetto {lettura.Dove}), velo {lettura.Display}, barra {lettura.Barra:0.0} px, " +
                  $"testo \"{lettura.Testo}\", lucio {(lucio != null ? "c'è" : "non c'è")}");
            // La foto un passo dopo il cambio di stato: se no il pannello mostra ancora il disegno di prima.
            if (!string.IsNullOrEmpty(caricamentoFotoPendente))
            {
                var nomeFoto = caricamentoFotoPendente;
                caricamentoFotoPendente = null;
                FotoCaricamento(nomeFoto);
            }
            if (!caricamentoFinaleFatto && scena == MenuPrincipale.NomeScenaGioco && lucio != null && !lettura.VeloVisibile)
            {
                caricamentoFinaleFatto = true;
                caricamentoScenaFinaleOk = true;
                caricamentoLucioOk = true;
                caricamentoVeloSparito = true;
                Segna($"caricamento: Bologna 1506 pronta a {t:0.00} s, velo sparito, Lucio c'è");
                // La camera e il pannello della scena nuova, non quelli del menu: la foto 2 è di Bologna.
                ChiudiHudProva();
                var hud = Object.FindAnyObjectByType<HudLucio>();
                PreparaHudProva(hud != null ? hud.GetComponent<UIDocument>() : null);
                if (HaCartellaFoto) caricamentoFotoPendente = "caricamento-2";
            }
            if (string.IsNullOrEmpty(caricamentoFotoPendente) && lettura.VeloVisibile && HaCartellaFoto &&
                !caricamentoFotoVeloFatta)
            {
                caricamentoFotoVeloFatta = true;
                caricamentoFotoPendente = "caricamento-1";
            }
        }

        static void AggiornaBarraCaricamento(float barra)
        {
            if (barra < 0f) return;
            if (caricamentoBarraPrecedente >= 0f && barra > caricamentoBarraPrecedente + 0.5f) caricamentoBarraCresciuta = true;
            caricamentoBarraPrecedente = barra;
        }

        /// <summary>La foto dell'HUD, con il velo dentro: la riga dice quanti pixel di pannello ci sono finiti.</summary>
        static void FotoCaricamento(string nome) =>
            Segna($"caricamento: {FotografiaPannello(Path.Combine(CartellaFoto, $"{nome}.png"))}");

        /// <summary>La riga ESITO della prova; i motivi dei fallimenti si sommano qui, una volta sola.</summary>
        static string EsitoCaricamento()
        {
            if (!caricamentoVeloVisto) caricamentoDettaglio += "il velo non si è mai visto; ";
            if (!caricamentoBarraCresciuta) caricamentoDettaglio += "la barra non è cresciuta; ";
            if (!caricamentoScenaFinaleOk)
                caricamentoDettaglio += $"alla fine la scena attiva non è {MenuPrincipale.NomeScenaGioco}; ";
            if (!caricamentoVeloSparito) caricamentoDettaglio += "il velo è ancora visibile; ";
            if (!caricamentoLucioOk) caricamentoDettaglio += "Lucio non c'è; ";
            var ok = caricamentoVeloVisto && caricamentoBarraCresciuta && caricamentoScenaFinaleOk &&
                     caricamentoVeloSparito && caricamentoLucioOk;
            return $"ESITO {(ok ? "ok" : "no")}: {(caricamentoDettaglio.Length > 0 ? caricamentoDettaglio : "velo visto, barra cresciuta, Bologna 1506 pronta senza velo e con Lucio")}";
        }

        sealed class LetturaCaricamento
        {
            public bool Oggetto;
            public string Dove = "nessuna";
            public string Display = "assente";
            public float Barra = -1f;
            public string Testo = "";
            public bool VeloVisibile;
        }

        /// <summary>Lo stato del velo: se ci sono due schermate (quella portata dietro e quella della scena nuova) vale quella visibile.</summary>
        static LetturaCaricamento LeggiCaricamento()
        {
            var schermate = Object.FindObjectsByType<SchermataCaricamento>(FindObjectsSortMode.None);
            if (schermate.Length == 0) return new LetturaCaricamento();
            var scelta = schermate[0];
            var lettura = LeggiVelo(scelta);
            foreach (var schermata in schermate)
            {
                var altra = LeggiVelo(schermata);
                if (!altra.VeloVisibile) continue;
                scelta = schermata;
                lettura = altra;
                break;
            }
            lettura.Oggetto = scelta != null;
            lettura.Dove = scelta != null ? scelta.gameObject.scene.name : "nessuna";
            return lettura;
        }

        static LetturaCaricamento LeggiVelo(SchermataCaricamento schermata)
        {
            var lettura = new LetturaCaricamento();
            var documento = schermata != null ? schermata.GetComponent<UIDocument>() : null;
            var albero = documento != null ? documento.rootVisualElement : null;
            if (albero == null) return lettura;
            var velo = albero.Q("radice") ?? albero;
            lettura.Display = velo.resolvedStyle.display.ToString();
            lettura.VeloVisibile = velo.resolvedStyle.display != DisplayStyle.None;
            var barra = albero.Q("barra");
            if (barra != null) lettura.Barra = barra.resolvedStyle.width;
            var testo = albero.Q<Label>("testo");
            if (testo != null) lettura.Testo = testo.text;
            return lettura;
        }

        /// <summary>Vero se la prova ha ricevuto <c>-foto</c>: senza, non scrive PNG.</summary>
        static bool HaCartellaFoto => !string.IsNullOrEmpty(SessionState.GetString(ChiaveFoto, ""));
    }
}
