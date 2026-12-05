using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>Un altezze-1506.tsv ridotto alle categorie che servono alle case, per le prove con piante finte.</summary>
    public static class AltezzeDiProva
    {
        public const string Categorie =
            "casa centro\tcategoria\tcentro\t11\t14\t3\tSM-PorticiAntica\tstimata\tdue o tre piani\n" +
            "casa strade maggiori\tcategoria\tstrade-maggiori\t12\t14\t3\tCEC-Portico\tstimata\tportico più alto\n" +
            "casa vicino alle mura\tcategoria\tmura\t8\t8\t2\tSM-PorticiAntica\tstimata\tun piano o due\n" +
            "casa lungo i canali\tcategoria\tcanali\t10\t14\t3\tCB-Canali\tstimata\tmugnai\n" +
            "portico\tcategoria\tcentro\t3.0\t3.8\t\tCEC-Portico\tstorica\t\n" +
            "piano terra\tcategoria\tcentro\t3.6\t3.6\t\tSM-PorticiAntica\tstimata\tportico più solaio\n" +
            "piano alto\tcategoria\tcentro\t3.1\t3.1\t\tSM-PorticiAntica\tstimata\tsolai lignei\n" +
            "sottotetto\tcategoria\tcentro\t2.0\t2.0\t\tSM-PorticiAntica\tstimata\tsotto il tetto\n" +
            "mura\tcategoria\tmura\t8\t8.5\t\tUNIBO-Mura\tmisurata\t\n" +
            "cassero di porta\tcategoria\tmura\t15\t15\t\tUNIBO-Mura\tstimata\tnessuna quota\n" +
            "torresotto\tcategoria\tmura\t20\t20\t\tUNIBO-Mura\tstimata\tnessuna quota\n" +
            "convento\tcategoria\tcentro\t11\t11\t3\tWP-SanDomenico\tstimata\tstima\n" +
            "chiostro\tcategoria\tcentro\t7.5\t7.5\t2\tWP-SantoStefano\tstimata\tdue ordini\n" +
            "mulino\tcategoria\tcanali\t7\t0\t2\tCB-Canali\tstimata\tdue piani\n" +
            "tintoria\tcategoria\tcanali\t5\t0\t1\tCB-Canali\tstimata\tcasotto\n";

        public static string Testo(string righe = "") => LettoreAltezze.Intestazione + "\n" + Categorie + righe;

        public static TabellaAltezze Tabella(string righe = "") => LettoreAltezze.Leggi(Testo(righe));

        public static AltezzeCase Case(ConfigAltezze config) => AltezzeCase.Da(Tabella(), config);

        public static ConfigAltezze Config() => ScriptableObject.CreateInstance<ConfigAltezze>();
    }
}
