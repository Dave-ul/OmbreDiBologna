using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Come si usano le righe di Dati/altezze-1506.tsv nella città: zone delle case, piani attorno a quelli della riga e
    /// tolleranze con cui un edificio generato si confronta con la sua riga (più larghe per le stime che per le misure).
    /// </summary>
    [CreateAssetMenu(menuName = "Ombre/Config altezze", fileName = "ConfigAltezze")]
    public sealed class ConfigAltezze : ScriptableObject
    {
        [Serializable]
        public struct StradaMaggiore
        {
            [Tooltip("Nome della via come in OpenStreetMap.")]
            public string Nome;
            [Tooltip("Sigla della fonte in Docs/storia-1506.md.")]
            public string Fonte;
        }

        [Header("Piani delle case")]
        [Tooltip("I piani della riga sono quelli delle case più alte della zona: le altre ne hanno fino a tanti in meno, a gradoni.")]
        [Min(0)] public int VariazionePiani = 1;
        [Tooltip("Sotto due piani dal capitello alla gronda non c'è un appiglio a portata di salto.")]
        [Min(1)] public int PianiMinimi = 2;

        [Header("Zone")]
        [Tooltip("Dalla frazione del cammino dal centro alle mura le case sono \"vicino alle mura\".")]
        [Range(0f, 1f)] public float SogliaMura = 0.75f;
        [Tooltip("Le case entro questa distanza (m) da un canale scoperto sono \"lungo i canali\".")]
        [Min(0f)] public float DistanzaCanale = 15f;
        [Tooltip("Le strade che vanno dal centro alle porte della cerchia: case \"sulle strade maggiori\" (nomi di oggi in OSM).")]
        public List<StradaMaggiore> StradeMaggiori = new()
        {
            new() { Nome = "Strada Maggiore", Fonte = "WP-Mura" },
            new() { Nome = "Via San Vitale", Fonte = "WP-Mura" },
            new() { Nome = "Via Zamboni", Fonte = "WP-Palazzo" },
            new() { Nome = "Via Mascarella", Fonte = "WP-Mura" },
            new() { Nome = "Via Santo Stefano", Fonte = "WP-Mura" },
            new() { Nome = "Via Castiglione", Fonte = "WP-Mura" },
            new() { Nome = "Via San Mamolo", Fonte = "WP-Mura" },
            new() { Nome = "Via Saragozza", Fonte = "WP-Mura" },
            new() { Nome = "Via Sant'Isaia", Fonte = "WP-Mura" },
            new() { Nome = "Via San Felice", Fonte = "WP-Mura" },
            new() { Nome = "Via Ugo Bassi", Fonte = "WP-Mura" },
            new() { Nome = "Via delle Lame", Fonte = "WP-Mura" },
            new() { Nome = "Via Galliera", Fonte = "WP-Mura" },
        };

        [Header("Tolleranze (metri e quota dell'altezza: vale la più larga)")]
        [Min(0f)] public float MisurataMetri = 0.5f;
        [Range(0f, 1f)] public float MisurataQuota = 0.01f;
        [Min(0f)] public float StoricaMetri = 1f;
        [Range(0f, 1f)] public float StoricaQuota = 0.03f;
        [Min(0f)] public float StimataMetri = 2f;
        [Range(0f, 1f)] public float StimataQuota = 0.15f;

        public bool Maggiore(string strada)
        {
            foreach (var s in StradeMaggiori)
                if (s.Nome == strada) return true;
            return false;
        }

        /// <summary>Di quanto un edificio può scostarsi da una riga alta <paramref name="altezza"/> con questa certezza.</summary>
        public float Tolleranza(CertezzaAltezza certezza, float altezza) => certezza switch
        {
            CertezzaAltezza.Misurata => Mathf.Max(MisurataMetri, altezza * MisurataQuota),
            CertezzaAltezza.Storica => Mathf.Max(StoricaMetri, altezza * StoricaQuota),
            _ => Mathf.Max(StimataMetri, altezza * StimataQuota),
        };

        /// <summary>Errori della configurazione; vuoto se va bene.</summary>
        public List<string> Errori()
        {
            var errori = new List<string>();
            if (PianiMinimi < 1) errori.Add("le case hanno almeno un piano");
            if (VariazionePiani < 0) errori.Add("la variazione dei piani non può essere negativa");
            if (SogliaMura < 0f || SogliaMura > 1f) errori.Add("la soglia delle mura va da 0 a 1");
            if (DistanzaCanale < 0f) errori.Add("la distanza dai canali non può essere negativa");
            if (MisurataMetri < 0f || StoricaMetri < 0f || StimataMetri < 0f) errori.Add("le tolleranze non possono essere negative");
            else if (MisurataMetri > StoricaMetri || StoricaMetri > StimataMetri) errori.Add("una misura è più stretta di una fonte storica, che è più stretta di una stima");
            return errori;
        }
    }
}
