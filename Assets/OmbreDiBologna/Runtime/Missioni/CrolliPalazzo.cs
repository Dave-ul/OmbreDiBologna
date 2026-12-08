using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Come sta un tratto del palazzo a un tempo dato.</summary>
    public enum StatoTratto
    {
        Intatto,
        Preavviso,
        Crollato,
    }

    /// <summary>
    /// Un pezzo del palazzo che crolla a tempo: l'istante del crollo, i secondi di preavviso e il volume (in pianta e
    /// quota) che resta sotto quando cade.
    /// </summary>
    public readonly struct TrattoCrollo
    {
        public readonly string Nome;
        public readonly float Istante;
        public readonly float Preavviso;
        public readonly Vector3 Centro;
        public readonly Vector3 MezzaEstensione;

        public TrattoCrollo(string nome, float istante, float preavviso, Vector3 centro, Vector3 mezzaEstensione)
        {
            Nome = nome;
            Istante = istante;
            Preavviso = preavviso;
            Centro = centro;
            MezzaEstensione = mezzaEstensione;
        }

        public bool Contiene(Vector3 punto)
        {
            var scarto = punto - Centro;
            return Mathf.Abs(scarto.x) <= MezzaEstensione.x &&
                   Mathf.Abs(scarto.y) <= MezzaEstensione.y &&
                   Mathf.Abs(scarto.z) <= MezzaEstensione.z;
        }
    }

    /// <summary>
    /// I crolli del palazzo Bentivoglio, senza scena: a un tempo dato dice lo stato di ogni tratto e chi è dentro un
    /// volume che crolla prende il danno della configurazione. L'ultimo crollo è la scadenza dell'obiettivo del salvataggio.
    /// </summary>
    public sealed class CrolliPalazzo
    {
        readonly ConfigGuasto config;
        readonly List<TrattoCrollo> tratti = new();

        public CrolliPalazzo(ConfigGuasto config) =>
            this.config = config != null ? config : throw new ArgumentNullException(nameof(config));

        public IReadOnlyList<TrattoCrollo> Tratti => tratti;

        /// <summary>L'istante dell'ultimo crollo; zero se non ci sono tratti.</summary>
        public float UltimoCrollo
        {
            get
            {
                var ultimo = 0f;
                foreach (var tratto in tratti) ultimo = Mathf.Max(ultimo, tratto.Istante);
                return ultimo;
            }
        }

        public void Aggiungi(TrattoCrollo tratto) => tratti.Add(tratto);

        /// <summary>
        /// I quattro tratti del palazzo, ricavati dai posti del piano: la facciata con la folla davanti, il cortile, la
        /// cappella e l'uscita sui tetti. L'ultimo cade quando scade l'obiettivo del salvataggio.
        /// </summary>
        public static CrolliPalazzo DelPalazzo(PostiMissioneGuasto posti, float altezzaPalazzo, ConfigGuasto config)
        {
            if (posti == null) throw new ArgumentNullException(nameof(posti));
            var crolli = new CrolliPalazzo(config);
            var mezzaAltezza = Mathf.Max(1f, altezzaPalazzo) * 0.5f;
            crolli.Aggiungi(TrattoConNome("facciata", posti.Folla, mezzaAltezza, PianoMissioneGuasto.LatoTratto,
                config.CrolloFacciata, config.Preavviso));
            crolli.Aggiungi(TrattoConNome("cortile", posti.Cortile, mezzaAltezza, PianoMissioneFuga.LatoCortile * 0.5f,
                config.CrolloCortile, config.Preavviso));
            crolli.Aggiungi(TrattoConNome("cappella", posti.Cappella, mezzaAltezza, PianoMissioneGuasto.LatoTratto,
                config.CrolloCappella, config.Preavviso));
            // L'uscita è sul tetto: il volume sta in quota, dove Lucio corre per salvarsi.
            crolli.Aggiungi(new TrattoCrollo("uscita", config.CrolloFinale, config.Preavviso, posti.UscitaTetti,
                new Vector3(PianoMissioneGuasto.LatoTratto, mezzaAltezza, PianoMissioneGuasto.LatoTratto)));
            return crolli;
        }

        static TrattoCrollo TrattoConNome(string nome, Vector3 punto, float mezzaAltezza, float mezzoLato,
            float istante, float preavviso) =>
            new(nome, istante, preavviso, new Vector3(punto.x, mezzaAltezza, punto.z),
                new Vector3(mezzoLato, mezzaAltezza, mezzoLato));

        public StatoTratto StatoDi(TrattoCrollo tratto, float tempo)
        {
            if (tempo >= tratto.Istante) return StatoTratto.Crollato;
            if (tempo >= tratto.Istante - tratto.Preavviso) return StatoTratto.Preavviso;
            return StatoTratto.Intatto;
        }

        /// <summary>La posizione è dentro il volume di un tratto che crolla proprio in questo intervallo di tempo.</summary>
        public int DanniSubiti(float daTempo, float aTempo, Vector3 posizione)
        {
            if (aTempo <= daTempo) return 0;
            var quanti = 0;
            foreach (var tratto in tratti)
                if (tratto.Istante > daTempo && tratto.Istante <= aTempo && tratto.Contiene(posizione)) quanti++;
            return quanti;
        }

        /// <summary>La salute tolta a Lucio in un passo: un tratto che crolla addosso vale <see cref="ConfigGuasto.DannoDaCrollo"/>.</summary>
        public float DannoSubito(float daTempo, float aTempo, Vector3 posizione) =>
            DanniSubiti(daTempo, aTempo, posizione) * config.DannoDaCrollo;
    }
}
