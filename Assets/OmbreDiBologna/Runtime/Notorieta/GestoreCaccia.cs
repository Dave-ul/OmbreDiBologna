using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Tiene la <see cref="CacciaComune"/> di tutte le guardie, dopo che ognuna ha deciso il suo stato. Quando la caccia comincia
    /// l'avvistamento è un reato; finché una guardia in caccia vede Lucio, le altre coinvolte sanno dov'è e se ne chiamano altre,
    /// le più vicine, fino al numero del livello di notorietà (<see cref="Rinforzi"/>). Quando la fuga riesce tornano tutte in ronda.
    /// </summary>
    public sealed class GestoreCaccia : MonoBehaviour
    {
        [SerializeField] ConfigNotorieta config;
        [SerializeField] NotorietaLucio lucio;

        readonly List<Vector3> posizioni = new();
        readonly List<bool> coinvolte = new();
        CacciaComune caccia;

        public CacciaComune Caccia => caccia;
        /// <summary>Guardie chiamate in rinforzo, per le prove.</summary>
        public int Chiamate { get; private set; }

        public void Imposta(ConfigNotorieta config, NotorietaLucio lucio)
        {
            this.config = config;
            this.lucio = lucio;
        }

        void Awake()
        {
            caccia = new CacciaComune(config);
            if (lucio == null) lucio = FindAnyObjectByType<NotorietaLucio>();
        }

        void LateUpdate()
        {
            if (lucio == null) return;
            var guardie = Guardia.Attive;
            var situazione = new SituazioneCaccia { PosizioneLucio = lucio.transform.position };
            foreach (var guardia in guardie)
            {
                var inCaccia = guardia.Stato == StatoGuardia.InCaccia;
                situazione.QualcunaInCaccia |= inCaccia;
                situazione.QualcunaCoinvolta |= guardia.Coinvolta;
                situazione.QualcunaLoVede |= inCaccia && guardia.UltimaVisibilita > 0f;
            }
            var esito = caccia.Aggiorna(situazione, Time.deltaTime);
            if (esito == EsitoCaccia.Iniziata) lucio.Commetti(Reato.Avvistato);
            if (esito == EsitoCaccia.Chiusa)
            {
                foreach (var guardia in guardie)
                    if (guardia.Coinvolta) guardia.Calma();
                return;
            }
            if (caccia.InCorso && situazione.QualcunaLoVede) Avvisa(guardie);
        }

        /// <summary>Le coinvolte sanno dov'è; le libere più vicine si aggiungono fin quante ne vuole il livello.</summary>
        void Avvisa(IReadOnlyList<Guardia> guardie)
        {
            var punto = caccia.UltimoAvvistamento;
            posizioni.Clear();
            coinvolte.Clear();
            foreach (var guardia in guardie)
            {
                posizioni.Add(guardia.transform.position);
                coinvolte.Add(guardia.Coinvolta);
            }
            var chiamate = Rinforzi.Scegli(posizioni, coinvolte, punto, Rinforzi.Volute(config, lucio.Livello), config.RaggioRinforzi);
            for (var i = 0; i < guardie.Count; i++)
                if (coinvolte[i]) guardie[i].Richiama(punto);
            foreach (var i in chiamate) guardie[i].Richiama(punto);
            Chiamate += chiamate.Count;
        }
    }
}
