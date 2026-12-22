using System;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Le foto di fianco a Lucio, da pochi metri, ai secondi chiesti con <c>-momenti 1.2,1.5</c> nella cartella di <c>-foto</c>:
    /// servono a vedere le animazioni in gioco. Senza <c>-momenti</c> non fa niente e le prove restano quelle di sempre.
    /// </summary>
    static class FotoDaVicino
    {
        const float Mira = 0.9f;
        /// <summary>Dove sta la telecamera rispetto a Lucio: di lato, poco sopra e un po' davanti.</summary>
        static readonly Vector3 Posto = new(3.2f, 0.6f, 1.2f);

        static float[] momenti;
        static string cartella;
        static int prossimo;

        public static void Scatta(string prova, float t, ControlloreLucio lucio)
        {
            if (momenti == null) Leggi();
            if (prossimo >= momenti.Length || t < momenti[prossimo] || string.IsNullOrEmpty(cartella)) return;
            Directory.CreateDirectory(cartella);
            var camera = new GameObject("Telecamera da vicino").AddComponent<Camera>();
            camera.nearClipPlane = 0.05f;
            var mira = lucio.transform.position + Vector3.up * Mira;
            camera.transform.position = mira + lucio.transform.rotation * Posto;
            camera.transform.LookAt(mira);
            var nome = string.Format(CultureInfo.InvariantCulture, "{0}-vicino-{1:00.00}.png", prova, momenti[prossimo]);
            FotografieBologna.Scatta(camera, Path.Combine(cartella, nome));
            Object.Destroy(camera.gameObject);
            if (Camera.main != null) FotografieBologna.Scatta(Camera.main, Path.Combine(cartella, nome.Replace("-vicino-", "-gioco-")));
            prossimo++;
        }

        static void Leggi()
        {
            var argomenti = Environment.GetCommandLineArgs();
            cartella = Valore(argomenti, "-foto");
            momenti = (Valore(argomenti, "-momenti") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(m => float.Parse(m, CultureInfo.InvariantCulture)).ToArray();
        }

        static string Valore(string[] argomenti, string nome)
        {
            var i = Array.IndexOf(argomenti, nome);
            return i >= 0 && i + 1 < argomenti.Length ? argomenti[i + 1] : null;
        }
    }
}
