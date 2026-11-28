using System;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Le armi di Lucio: il pugnale, corto e rapido, e la spada, lunga e lenta.</summary>
    public enum Arma { Pugnale, Spada }

    /// <summary>
    /// Come si comporta un'arma: quanto fa male, fin dove arriva, quanto ci mette a caricare e a rimettersi, quanto ferma
    /// parando e quanto rende un contrattacco.
    /// </summary>
    [Serializable]
    public sealed class ParametriArma
    {
        [Tooltip("Salute tolta da un colpo.")]
        [Min(0f)] public float Danno = 1f;
        [Tooltip("Fin dove arriva il colpo, in pianta da centro a centro (m).")]
        [Min(0f)] public float Portata = 1f;
        [Tooltip("Ampiezza dell'arco del colpo davanti a chi colpisce, da un lato all'altro (gradi).")]
        [Range(0f, 360f)] public float Angolo = 90f;
        [Tooltip("Dall'inizio dell'attacco al colpo: il caricamento che si vede (s).")]
        [Min(0f)] public float Anticipo = 0f;
        [Tooltip("Dopo il colpo, prima di poter fare altro (s).")]
        [Min(0f)] public float Recupero = 0f;
        [Tooltip("Secondi minimi tra l'inizio di un attacco e l'inizio del successivo.")]
        [Min(0f)] public float Ricarica = 0f;
        [Tooltip("Dall'inizio della parata, per tanto ferma un colpo (s).")]
        [Min(0f)] public float FinestraParata = 0f;
        [Tooltip("Dopo una parata riuscita, il contrattacco fa tante volte il danno.")]
        [Min(1f)] public float MoltiplicatoreContrattacco = 1f;
    }

    /// <summary>
    /// Costanti del combattimento ravvicinato: le due armi di Lucio, parata, schivata, colpi subiti, l'arma delle guardie,
    /// le loro difese e i turni con cui attaccano una alla volta, e l'aggancio del bersaglio.
    /// </summary>
    [CreateAssetMenu(menuName = "Ombre/Config combattimento", fileName = "ConfigCombattimento")]
    public sealed class ConfigCombattimento : ScriptableObject
    {
        [Header("Armi di Lucio")]
        [Tooltip("Il pugnale: colpi rapidi, corti e stretti; para poco ma contrattacca forte.")]
        public ParametriArma Pugnale = new()
        {
            Danno = 18f, Portata = 1.7f, Angolo = 70f, Anticipo = 0.15f, Recupero = 0.25f, Ricarica = 0.45f,
            FinestraParata = 0.2f, MoltiplicatoreContrattacco = 3.5f,
        };
        [Tooltip("La spada: colpi lenti, lunghi e larghi; para meglio ma contrattacca meno.")]
        public ParametriArma Spada = new()
        {
            Danno = 28f, Portata = 2.1f, Angolo = 100f, Anticipo = 0.3f, Recupero = 0.35f, Ricarica = 0.7f,
            FinestraParata = 0.3f, MoltiplicatoreContrattacco = 2f,
        };

        [Header("Parata, schivata e colpi subiti da Lucio")]
        [Tooltip("Finita la finestra senza colpi, Lucio resta scoperto per tanto (s).")]
        [Min(0f)] public float RecuperoParata = 0.35f;
        [Tooltip("Secondi minimi tra l'inizio di una parata e la successiva.")]
        [Min(0f)] public float RicaricaParata = 0.6f;
        [Tooltip("Dopo una parata riuscita, un attacco che parte entro tanto è un contrattacco (s).")]
        [Min(0f)] public float FinestraContrattacco = 1f;
        [Tooltip("Quanto dura la schivata (s).")]
        [Min(0f)] public float DurataSchivata = 0.35f;
        [Tooltip("Dall'inizio della schivata, per tanto i colpi non lo toccano (s).")]
        [Min(0f)] public float InvulnerabilitaSchivata = 0.3f;
        [Tooltip("Quanto si sposta Lucio schivando (m).")]
        [Min(0f)] public float DistanzaSchivata = 3f;
        [Tooltip("Secondi minimi tra l'inizio di una schivata e la successiva.")]
        [Min(0f)] public float RicaricaSchivata = 0.8f;
        [Tooltip("Colpito, Lucio barcolla per tanto senza poter agire (s).")]
        [Min(0f)] public float BarcolloLucio = 0.45f;
        [Tooltip("Una pressione fatta mentre Lucio è occupato aspetta tanto prima di perdersi (s).")]
        [Min(0f)] public float MemoriaComando = 0.25f;

        [Header("Guardie")]
        [Tooltip("L'arma delle guardie: carica a lungo, così una schivata o un contrattacco la colgono scoperta.")]
        public ParametriArma ArmaGuardia = new()
        {
            Danno = 20f, Portata = 1.9f, Angolo = 90f, Anticipo = 0.6f, Recupero = 0.6f, Ricarica = 0f,
            FinestraParata = 0f, MoltiplicatoreContrattacco = 1f,
        };
        [Tooltip("Salute di una guardia sana.")]
        [Min(1f)] public float SaluteGuardia = 60f;
        [Tooltip("Parata da Lucio, la guardia resta sbilanciata per tanto (s).")]
        [Min(0f)] public float SbilanciamentoGuardia = 1.2f;
        [Tooltip("Colpita mentre aspetta o recupera, la guardia barcolla per tanto (s).")]
        [Min(0f)] public float BarcolloGuardia = 0.4f;
        [Tooltip("Arco davanti in cui la guardia che aspetta il turno ferma i colpi semplici di Lucio (gradi).")]
        [Range(0f, 360f)] public float AngoloDifesa = 120f;
        [Tooltip("In caccia, entro tanto da Lucio la guardia combatte (m).")]
        [Min(0f)] public float DistanzaIngaggio = 6f;
        [Tooltip("Chi aspetta il turno resta a tanto da Lucio (m).")]
        [Min(0f)] public float DistanzaAttesa = 3.5f;
        [Tooltip("Gradi al secondo con cui la guardia segue Lucio mentre carica il colpo: una schivata di lato la fa mancare.")]
        [Min(0f)] public float RotazioneInAttacco = 90f;
        [Tooltip("Oltre questo dislivello tra i piedi i colpi non arrivano (m).")]
        [Min(0f)] public float DislivelloMassimo = 1f;
        [Tooltip("La guardia col turno comincia l'attacco solo con Lucio entro quest'arco davanti (gradi).")]
        [Range(0f, 360f)] public float AngoloInizioAttacco = 40f;

        [Header("Turni delle guardie")]
        [Tooltip("Finito un attacco, secondi prima che un'altra guardia prenda il turno.")]
        [Min(0f)] public float PausaTraTurni = 0.8f;
        [Tooltip("Una guardia col turno che non comincia ad attaccare entro tanto lo lascia (s).")]
        [Min(0f)] public float DurataMassimaTurno = 4f;

        [Header("Aggancio")]
        [Tooltip("Attaccando o parando, Lucio si gira verso la guardia più vicina entro tanto, in pianta (m).")]
        [Min(0f)] public float RaggioAggancio = 3.5f;
        [Tooltip("Arco attorno a dove guarda la telecamera in cui cerca prima la guardia; se lì non ce n'è, la cerca tutto intorno (gradi).")]
        [Range(0f, 360f)] public float AngoloAggancio = 120f;

        public ParametriArma Parametri(Arma arma) => arma == Arma.Spada ? Spada : Pugnale;
    }
}
