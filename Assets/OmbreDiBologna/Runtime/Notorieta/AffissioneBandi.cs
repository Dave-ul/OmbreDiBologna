using System.Collections.Generic;

namespace OmbreDiBologna
{
    /// <summary>
    /// Quali bandi stanno sui muri: restano quelli affissi, togliendo prima gli ultimi se sono troppi; se ne mancano si riaffiggono
    /// prima quelli mai strappati, poi quelli strappati da più tempo, così un bando appena strappato non ricompare subito.
    /// </summary>
    public static class AffissioneBandi
    {
        /// <param name="strappati">Quando è stato strappato ogni bando; meno infinito se mai.</param>
        public static bool[] Scegli(IReadOnlyList<bool> affissi, IReadOnlyList<float> strappati, int voluti)
        {
            var scelta = new bool[affissi.Count];
            var tenuti = 0;
            for (var i = 0; i < affissi.Count; i++)
            {
                if (!affissi[i] || tenuti >= voluti) continue;
                scelta[i] = true;
                tenuti++;
            }
            if (tenuti >= voluti) return scelta;
            var liberi = new List<int>();
            for (var i = 0; i < scelta.Length; i++)
                if (!scelta[i]) liberi.Add(i);
            liberi.Sort((a, b) => strappati[a] != strappati[b] ? strappati[a].CompareTo(strappati[b]) : a.CompareTo(b));
            for (var i = 0; i < liberi.Count && tenuti < voluti; i++, tenuti++) scelta[liberi[i]] = true;
            return scelta;
        }
    }
}
