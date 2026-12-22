using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>I soli valori delle macchine pure di Lucio che servono a scegliere l'animazione.</summary>
    public struct StatoFiguraLucio
    {
        public StatoMovimento Movimento;
        public bool InAria;
        public float VelocitaVerticale;
        public bool Accovacciata;
        public float VelocitaOrizzontale;
        public StatoArrampicata Arrampicata;
        public bool RampinoInSalita;
        public bool VersoSommita;
        /// <summary>Lungo il muro: -1 a sinistra, 0 in verticale o fermo, 1 a destra.</summary>
        public int DirezioneSpostamento;
        public float ProgressoAppeso;
        public StatoParkour Parkour;
        public float ProgressoParkour;
        public FaseLucio Fase;
        public float ProgressoFase;
        public Arma Arma;
        public bool InGuardia;
        public bool InAcqua;
        public bool Immersa;
        public float VelocitaAcqua;
        public bool InTuffo;
        public float ProgressoTuffo;
        public bool Atterraggio;
        public float ProgressoAtterraggio;
        public bool Sconfitto;
        public bool InAttaccoFurtivo;
        public bool FurtivoPiombata;
        public float ProgressoFurtivo;
        public bool Chinarsi;
        public float ProgressoChinarsi;
        /// <summary>Nella finestra subito dopo un tiro, da fermo o in cammino.</summary>
        public bool Lancio;
        /// <summary>Da 0 (il tiro è appena partito) a 1 (braccio tornato giù).</summary>
        public float ProgressoLancio;
        public bool Parla;
        public bool Racconta;
        public bool Seduto;
        public bool BracciaConserte;
    }

    /// <summary>I soli valori delle macchine pure di una guardia che servono a scegliere l'animazione.</summary>
    public struct StatoFiguraGuardia
    {
        public FaseCombattimento Fase;
        public float ProgressoFase;
        public bool InGuardia;
        public bool VittimaFurtiva;
        public float ProgressoVittima;
        public bool Accecata;
        /// <summary>L'agente è fermo: solo allora la guardia accecata tossisce sul posto.</summary>
        public bool Ferma;
        public float VelocitaOrizzontale;
    }

    /// <summary>I soli valori di un popolano che servono a scegliere l'animazione.</summary>
    public struct StatoFiguraPopolano
    {
        public float VelocitaOrizzontale;
        public bool Chinarsi;
        public float ProgressoChinarsi;
        public bool Racconta;
        public bool Parla;
        public bool Tosse;
        public bool Seduto;
        public bool BracciaConserte;
    }

    /// <summary>I soli valori di un personaggio delle missioni che servono a scegliere l'animazione.</summary>
    public struct StatoFiguraPersonaggio
    {
        public float VelocitaOrizzontale;
        public bool Parla;
        public bool Racconta;
        public bool Tosse;
        public bool Seduto;
        public bool BracciaConserte;
        public bool Sconfitto;
        public float Progresso;
        /// <summary>La figura è in un dialogo: chi non parla sta in Idle.</summary>
        public bool InDialogo;
    }

    /// <summary>
    /// Scelta dell'animazione di Lucio, pura: priorità sconfitta > furtivo > combattimento > acqua > corda > appeso >
    /// parkour > aria > accovacciata > locomozione; i gesti (chinarsi, parlare, raccontare, seduto, braccia conserte)
    /// stanno sopra locomozione e accovacciata.
    /// </summary>
    public static class SceltaAnimazioneLucio
    {
        public static ComandoAnimazione Di(in StatoFiguraLucio s)
        {
            if (s.Sconfitto) return ComandoAnimazione.Di(AnimazioneFigura.CadutaIndietro, 0f, 1f);
            if (s.InAttaccoFurtivo)
                return ComandoAnimazione.Di(s.FurtivoPiombata ? AnimazioneFigura.FurtivoPiombata : AnimazioneFigura.FurtivoColpo,
                    0f, s.ProgressoFurtivo);
            switch (s.Fase)
            {
                case FaseLucio.Schivata:
                    return ComandoAnimazione.Di(AnimazioneFigura.Schivata, 0f, s.ProgressoFase);
                case FaseLucio.Anticipo:
                case FaseLucio.Recupero:
                    return ComandoAnimazione.Di(s.Arma == Arma.Spada ? AnimazioneFigura.AttaccoSpada : AnimazioneFigura.AttaccoPugnale,
                        0f, s.ProgressoFase, s.Fase == FaseLucio.Anticipo ? SegmentoAnimazione.Anticipo : SegmentoAnimazione.Recupero);
                case FaseLucio.Parata:
                case FaseLucio.RecuperoParata:
                    return ComandoAnimazione.Di(AnimazioneFigura.Parata, 0f, s.ProgressoFase);
                case FaseLucio.Barcollo:
                    return ComandoAnimazione.Di(AnimazioneFigura.Colpito, 0f, s.ProgressoFase);
            }
            if (s.InGuardia) return ComandoAnimazione.Di(AnimazioneFigura.InGuardia);
            if (s.InAcqua)
                return ComandoAnimazione.Di(s.VelocitaAcqua > 0.1f ? AnimazioneFigura.Nuoto : AnimazioneFigura.Galleggia,
                    s.VelocitaAcqua);
            if (s.RampinoInSalita) return ComandoAnimazione.Di(AnimazioneFigura.Corda);
            if (s.Arrampicata == StatoArrampicata.InSalita && s.VersoSommita)
                return ComandoAnimazione.Di(AnimazioneFigura.SalitaBordo, 0f, s.ProgressoAppeso);
            if (s.Arrampicata == StatoArrampicata.InSalita && s.DirezioneSpostamento != 0)
                return ComandoAnimazione.Di(AnimazioneFigura.SpostamentoAppeso);
            if (s.Arrampicata == StatoArrampicata.Aggrappato && s.DirezioneSpostamento != 0)
                return ComandoAnimazione.Di(AnimazioneFigura.SpostamentoAppeso);
            if (s.Arrampicata == StatoArrampicata.Aggrappato) return ComandoAnimazione.Di(AnimazioneFigura.Appeso);
            if (s.Arrampicata == StatoArrampicata.InSalita && s.DirezioneSpostamento == 0)
                return ComandoAnimazione.Di(AnimazioneFigura.Pioli);
            if (s.Parkour != StatoParkour.Libera)
                return ComandoAnimazione.Di(AnimazioneFigura.Scavalco, 0f, s.ProgressoParkour);
            if (s.Atterraggio) return ComandoAnimazione.Di(AnimazioneFigura.Atterraggio, 0f, s.ProgressoAtterraggio);
            if (s.InAria)
            {
                if (s.InTuffo) return ComandoAnimazione.Di(AnimazioneFigura.Tuffo, 0f, s.ProgressoTuffo);
                return ComandoAnimazione.Di(s.VelocitaVerticale > 0f ? AnimazioneFigura.Salto : AnimazioneFigura.Volo);
            }
            if (s.Movimento == StatoMovimento.Scivolata)
                return ComandoAnimazione.Di(AnimazioneFigura.Scivolata, s.VelocitaOrizzontale);
            if (s.Chinarsi) return ComandoAnimazione.Di(AnimazioneFigura.Chinarsi, 0f, s.ProgressoChinarsi);
            if (s.Lancio) return ComandoAnimazione.Di(AnimazioneFigura.Lancio, 0f, s.ProgressoLancio, SegmentoAnimazione.Recupero);
            if (s.Parla) return ComandoAnimazione.Di(AnimazioneFigura.Parla);
            if (s.Racconta) return ComandoAnimazione.Di(AnimazioneFigura.Racconta);
            if (s.Seduto) return ComandoAnimazione.Di(AnimazioneFigura.Seduto);
            if (s.BracciaConserte) return ComandoAnimazione.Di(AnimazioneFigura.BracciaConserte);
            if (s.Accovacciata) return ComandoAnimazione.Di(AnimazioneFigura.Accovacciata, s.VelocitaOrizzontale);
            return ComandoAnimazione.Di(AnimazioneFigura.Locomozione, s.VelocitaOrizzontale);
        }
    }

    /// <summary>Scelta dell'animazione di una guardia: furtivo > sconfitta > accecata > combattimento > locomozione.</summary>
    public static class SceltaAnimazioneGuardia
    {
        public static ComandoAnimazione Di(in StatoFiguraGuardia s)
        {
            // La vittima risulta abbattuta già a metà della sequenza: finisce la sua caduta, non ne comincia un'altra.
            if (s.VittimaFurtiva) return ComandoAnimazione.Di(AnimazioneFigura.FurtivoVittima, 0f, s.ProgressoVittima);
            if (s.Fase == FaseCombattimento.Abbattuta) return ComandoAnimazione.Di(AnimazioneFigura.CadutaIndietro, 0f, 1f);
            if (s.Accecata && s.Ferma) return ComandoAnimazione.Di(AnimazioneFigura.Tosse);
            switch (s.Fase)
            {
                case FaseCombattimento.Anticipo:
                case FaseCombattimento.Recupero:
                    return ComandoAnimazione.Di(AnimazioneFigura.AttaccoSpada, 0f, s.ProgressoFase,
                        s.Fase == FaseCombattimento.Anticipo ? SegmentoAnimazione.Anticipo : SegmentoAnimazione.Recupero);
                case FaseCombattimento.Sbilanciata:
                    return ComandoAnimazione.Di(AnimazioneFigura.Sbilanciata, 0f, s.ProgressoFase);
                case FaseCombattimento.Barcollo:
                    return ComandoAnimazione.Di(AnimazioneFigura.Colpito, 0f, s.ProgressoFase);
                case FaseCombattimento.Attesa:
                    if (s.InGuardia) return ComandoAnimazione.Di(AnimazioneFigura.InGuardia);
                    break;
            }
            return ComandoAnimazione.Di(AnimazioneFigura.Locomozione, s.VelocitaOrizzontale);
        }
    }

    /// <summary>Scelta dell'animazione di un popolano: racconta > chinarsi > tosse > parla > seduto > braccia conserte > passo.</summary>
    public static class SceltaAnimazionePopolano
    {
        public static ComandoAnimazione Di(in StatoFiguraPopolano s)
        {
            if (s.Racconta) return ComandoAnimazione.Di(AnimazioneFigura.Racconta);
            if (s.Chinarsi) return ComandoAnimazione.Di(AnimazioneFigura.Chinarsi, 0f, s.ProgressoChinarsi);
            if (s.Tosse) return ComandoAnimazione.Di(AnimazioneFigura.Tosse);
            if (s.Parla) return ComandoAnimazione.Di(AnimazioneFigura.Parla);
            if (s.Seduto) return ComandoAnimazione.Di(AnimazioneFigura.Seduto);
            if (s.BracciaConserte) return ComandoAnimazione.Di(AnimazioneFigura.BracciaConserte);
            return ComandoAnimazione.Di(AnimazioneFigura.Locomozione, s.VelocitaOrizzontale);
        }
    }

    /// <summary>Scelta dell'animazione di un personaggio delle missioni: sconfitto > racconta > tosse > parla > seduto > braccia conserte > passo.</summary>
    public static class SceltaAnimazionePersonaggio
    {
        public static ComandoAnimazione Di(in StatoFiguraPersonaggio s)
        {
            if (s.Sconfitto) return ComandoAnimazione.Di(AnimazioneFigura.CadutaIndietro, 0f, 1f);
            // In un dialogo chi ascolta sta in Idle, o cammina se sta camminando.
            if (s.InDialogo && !s.Parla) return ComandoAnimazione.Di(AnimazioneFigura.Locomozione, s.VelocitaOrizzontale);
            if (s.Racconta) return ComandoAnimazione.Di(AnimazioneFigura.Racconta);
            if (s.Tosse) return ComandoAnimazione.Di(AnimazioneFigura.Tosse);
            if (s.Parla) return ComandoAnimazione.Di(AnimazioneFigura.Parla);
            if (s.Seduto) return ComandoAnimazione.Di(AnimazioneFigura.Seduto);
            if (s.BracciaConserte) return ComandoAnimazione.Di(AnimazioneFigura.BracciaConserte);
            return ComandoAnimazione.Di(AnimazioneFigura.Locomozione, s.VelocitaOrizzontale);
        }
    }
}
