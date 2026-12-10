using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Le prove dell'HUD: leggono i valori DAL PANNELLO (testi delle Label, larghezza della barra, left dei segni della
    /// bussola, posizione e colore degli indicatori) e scattano foto che uniscono la camera di gioco e il pannello UI Toolkit.
    /// hud-base (salute, notorietà, attrezzo scelto che cambia con 2 e 3, scorta che scende dopo un coltello), hud-bussola
    /// (la telecamera gira di 90° in due passi e N, E e il Mercante si spostano come dice CalcoloBussola), hud-sospetto
    /// (già ricercato, la sentinella lo caccia: indicatore sul bordo, poi la fuga riesce e sparisce; Lucio ferito e la barra
    /// si accorcia).
    /// </summary>
    public static partial class ProvaGuardie
    {
        const string CartellaHud = "/tmp/claude-1000";
        const int LarghezzaHud = 1280;
        const int AltezzaHud = 720;

        const string ChiaveCartellaFoto = "OmbreDiBologna.ProvaGuardie.CartellaFoto";

        /// <summary>La cartella delle foto HUD delle prove: le prove delle missioni la spostano con <c>-foto</c>.</summary>
        internal static void ImpostaCartellaFoto(string cartella)
        {
            // In SessionState perché entrare in Play ricarica il dominio: un campo statico tornerebbe al valore di prima.
            if (!string.IsNullOrWhiteSpace(cartella)) SessionState.SetString(ChiaveCartellaFoto, cartella);
        }

        static string CartellaFoto =>
            SessionState.GetString(ChiaveCartellaFoto, "") is { Length: > 0 } cartella ? cartella : CartellaHud;

        /// <summary>La cartella scelta con <c>-foto</c>, per le prove che scattano da sole.</summary>
        internal static string CartellaFotoProva => CartellaFoto;

        static RenderTexture schermoGioco;
        static RenderTexture schermoHud;
        static UIDocument documentoHud;
        static PanelSettings pannelloHud;
        static bool pannelloHudToccato;
        static bool dannoApplicato;

        /// <summary>Nella piazza in vista della sentinella ma fuori dal suo cono stretto: dal vicolo sud.</summary>
        static readonly Vector3 PartenzaHud = CostruttorePiazzaGuardie.PartenzaLucio;

        static void AggiungiProgrammiHud()
        {
            Programmi["hud-base"] = new Prova
            {
                Durata = 6f, Partenza = () => PartenzaHud, Imbardata = 0f, Hud = true, Guardie = new[] { Sentinella },
                Programma = new[]
                {
                    Premi(1f, 1.15f, Key.Digit2), Premi(2f, 2.15f, Key.Digit3), Premi(3f, 3.15f, Key.Digit1),
                    Premi(3.6f, 3.75f, Key.V),
                },
                Foto = new[] { 0.5f, 1.5f, 4.6f },
            };
            Programmi["hud-bussola"] = new Prova
            {
                Durata = 7f, Partenza = () => PartenzaHud, Imbardata = 0f, Hud = true,
                Giri = new[] { GiroA(2.5f, -45f, 0f), GiroA(4.5f, -90f, 0f) },
                Foto = new[] { 1f, 3f, 5f },
            };
            Programmi["hud-bologna"] = new Prova
            {
                Durata = 7f, Partenza = () => Vector3.zero, Imbardata = 0f, Hud = true,
                Scena = "Assets/OmbreDiBologna/Scene/Bologna1506.unity",
                Giri = new[] { GiroA(3.5f, 90f, 0f) },
                Foto = new[] { 2.5f, 5f },
            };
            Programmi["hud-sospetto"] = new Prova
            {
                Durata = 26f, Partenza = () => VersoLAndrone, Imbardata = 0f, Hud = true, Notorieta = Ricercato,
                Guardie = new[] { Sentinella },
                Programma = new[] { Premi(3f, 7.5f, Key.D), Premi(7.5f, 8f, Key.W) },
                DannoA = 10f, Danno = 35f,
                Foto = new[] { 6f, 21f },
            };
        }

        /// <summary>
        /// Il gioco e il pannello rendono in due RenderTexture: la foto li unisce, così l'interfaccia finisce nel PNG. Senza
        /// argomento si fotografa l'HUD; le prove delle schermate passano il loro documento (menu, pausa, mappa: la copia del
        /// pannello è la stessa per tutti, quindi il targetTexture vale per tutta l'interfaccia).
        /// </summary>
        internal static void PreparaHudProva(UIDocument documento = null)
        {
            documentoHud = documento != null ? documento : Object.FindAnyObjectByType<HudLucio>()?.GetComponent<UIDocument>();
            if (documentoHud == null || Camera.main == null) return;
            schermoGioco = new RenderTexture(LarghezzaHud, AltezzaHud, 24, RenderTextureFormat.ARGB32) { name = "Prova HUD, gioco" };
            schermoHud = new RenderTexture(LarghezzaHud, AltezzaHud, 24, RenderTextureFormat.ARGB32) { name = "Prova HUD, pannello" };
            Camera.main.targetTexture = schermoGioco;
            pannelloHud = documentoHud.panelSettings;
            pannelloHud.clearColor = true;
            pannelloHud.colorClearValue = new Color(0f, 0f, 0f, 0f);
            pannelloHud.targetTexture = schermoHud;
            pannelloHudToccato = true;
        }

        internal static void ChiudiHudProva()
        {
            if (!pannelloHudToccato) return;
            if (Camera.main != null) Camera.main.targetTexture = null;
            if (pannelloHud != null) pannelloHud.targetTexture = null;
            if (schermoGioco != null) Object.Destroy(schermoGioco);
            if (schermoHud != null) Object.Destroy(schermoHud);
            pannelloHudToccato = false;
            documentoHud = null;
            pannelloHud = null;
        }

        /// <summary>Scatta la foto del gioco con l'interfaccia sopra, nel percorso dato.</summary>
        static void FotografiaHud(string prova, int numero) => righe.Add(FotografiaHudProva(prova.Replace("hud-", ""), numero));

        /// <summary>La foto dell'HUD per le prove delle missioni, che raccolgono il riscontro da sole.</summary>
        internal static string FotografiaHudProva(string nome, int numero) =>
            FotografiaPannello(Path.Combine(CartellaFoto, $"hud-{nome}-{numero}.png"));

        /// <summary>La cartella in cui le prove delle missioni scrivono le foto.</summary>
        internal static string CartellaFotoDelleProve => CartellaFoto;

        /// <summary>
        /// La foto dell'HUD da una camera messa a mano: le prove delle missioni la usano quando la telecamera di gioco
        /// finisce dentro un muro. La camera rende nella stessa RenderTexture del gioco, poi si rimette quella principale.
        /// </summary>
        internal static string FotografiaHudDaCamera(string nome, int numero, Camera camera)
        {
            if (camera == null || schermoGioco == null)
                return $"foto {nome} non scattata: camera o RenderTexture mancante";
            var principale = Camera.main;
            if (principale != null) principale.targetTexture = null;
            camera.targetTexture = schermoGioco;
            camera.Render();
            var esito = FotografiaHudProva(nome, numero);
            camera.targetTexture = null;
            if (principale != null) principale.targetTexture = schermoGioco;
            return esito;
        }

        /// <summary>Unisce la camera di gioco e il pannello in un PNG; se il pannello non ha disegnato niente lo dice.</summary>
        internal static string FotografiaPannello(string percorso)
        {
            if (schermoGioco == null || schermoHud == null)
                return $"foto {percorso} non scattata: la prova non ha preparato le RenderTexture";
            var gioco = new Texture2D(LarghezzaHud, AltezzaHud, TextureFormat.RGBA32, false);
            RenderTexture.active = schermoGioco;
            gioco.ReadPixels(new Rect(0, 0, LarghezzaHud, AltezzaHud), 0, 0);
            gioco.Apply();
            var sopra = new Texture2D(LarghezzaHud, AltezzaHud, TextureFormat.RGBA32, false);
            RenderTexture.active = schermoHud;
            sopra.ReadPixels(new Rect(0, 0, LarghezzaHud, AltezzaHud), 0, 0);
            sopra.Apply();
            RenderTexture.active = null;
            var sottoPx = gioco.GetPixels32();
            var sopraPx = sopra.GetPixels32();
            var opachi = 0;
            for (var i = 0; i < sottoPx.Length; i++)
            {
                var s = sopraPx[i];
                if (s.a == 0) continue;
                opachi++;
                var a = s.a / 255f;
                sottoPx[i] = new Color32(
                    (byte)(s.r * a + sottoPx[i].r * (1f - a)),
                    (byte)(s.g * a + sottoPx[i].g * (1f - a)),
                    (byte)(s.b * a + sottoPx[i].b * (1f - a)),
                    255);
            }
            gioco.SetPixels32(sottoPx);
            gioco.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(percorso));
            File.WriteAllBytes(percorso, gioco.EncodeToPNG());
            Object.Destroy(gioco);
            Object.Destroy(sopra);
            return $"foto {percorso} pixel di pannello {opachi}";
        }

        /// <summary>I valori letti dal pannello: testi, barra, striscia della bussola e indicatori.</summary>
        static string RigaHud()
        {
            var radice = documentoHud != null ? documentoHud.rootVisualElement : null;
            if (radice == null) return " | hud assente";
            var barra = radice.Q("riempimento-salute");
            var stelle = radice.Q<Label>("stelle");
            var soldi = radice.Q<Label>("soldi");
            var scelta = radice.Q<Label>("attrezzo-scelto");
            var voci = radice.Q("ruota")?.Children().OfType<Label>()
                .Select(v => v.text + (v.ClassListContains("voce--scelta") ? "*" : "")) ?? Enumerable.Empty<string>();
            var cardini = string.Concat(Enumerable.Range(0, 8).Select(i =>
            {
                var c = radice.Q<Label>($"cardinale-{i}");
                if (c == null) return "";
                var visibile = c.resolvedStyle.display != DisplayStyle.None;
                return $"{c.text}{(visibile ? Lunghezza(c.style.left).ToString("0.0", CultureInfo.InvariantCulture) : "-")} ";
            }));
            var punti = radice.Q("punti-bussola")?.Children().OfType<Label>()
                .Where(p => p.resolvedStyle.display != DisplayStyle.None)
                .Select(p => string.Format(CultureInfo.InvariantCulture, "{0}@{1:0.0}", p.text, Lunghezza(p.style.left))) ??
                        Enumerable.Empty<string>();
            var indicatori = radice.Q("indicatori")?.Children().OfType<Label>()
                .Where(i => i.resolvedStyle.display != DisplayStyle.None)
                .Select(i => string.Format(CultureInfo.InvariantCulture, "({0:0},{1:0}) rot {2:0} col #{3}",
                    Lunghezza(i.style.left), Lunghezza(i.style.top), i.style.rotate.value.angle.ToDegrees(),
                    ColorUtility.ToHtmlStringRGB(i.resolvedStyle.color))) ?? Enumerable.Empty<string>();
            return string.Format(CultureInfo.InvariantCulture,
                " | hud barra {0:0.0} stelle {1} soldi {2} scelta {3} voci {4} cardini {5}punti {6} indicatori {7}",
                barra != null ? barra.resolvedStyle.width : -1f, stelle != null ? stelle.text : "-",
                soldi != null ? soldi.text : "-", scelta != null ? scelta.text : "-", string.Join("|", voci), cardini,
                string.Join(", ", punti), string.Join(" ", indicatori));
        }

        static float Lunghezza(StyleLength lunghezza) => lunghezza.value.value;
    }
}
