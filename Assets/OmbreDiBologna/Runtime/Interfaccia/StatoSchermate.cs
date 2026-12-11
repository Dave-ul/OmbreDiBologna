using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Le schermate che fermano il gioco: si gioca, oppure si è in pausa, nelle opzioni, nella mappa, nei comandi o nel taccuino.</summary>
    public enum SchermataGioco
    {
        Gioco,
        Pausa,
        Opzioni,
        Mappa,
        Comandi,
        Taccuino,
    }

    /// <summary>Com'era il gioco prima che si aprisse una schermata: da rimettere quando si torna a giocare.</summary>
    public readonly struct RipristinoInterfaccia
    {
        public RipristinoInterfaccia(float timeScale, CursorLockMode cursore, bool cursoreVisibile)
        {
            TimeScale = timeScale;
            Cursore = cursore;
            CursoreVisibile = cursoreVisibile;
        }

        public float TimeScale { get; }
        public CursorLockMode Cursore { get; }
        public bool CursoreVisibile { get; }
    }

    /// <summary>
    /// Le schermate del gioco (pausa, opzioni, mappa) e il ritorno indietro di un livello: dalla mappa o dalle opzioni si
    /// torna da dove si è arrivati (pausa o gioco), dalla pausa si torna a giocare. Tiene il tempo e il cursore di com'erano
    /// prima: è logica pura, il MonoBehaviour legge e applica.
    /// </summary>
    public sealed class StatoSchermate
    {
        public SchermataGioco Schermata { get; private set; } = SchermataGioco.Gioco;

        /// <summary>La schermata da cui si è arrivati a questa: l'indietro torna lì.</summary>
        public SchermataGioco Precedente { get; private set; } = SchermataGioco.Gioco;

        public bool InGioco => Schermata == SchermataGioco.Gioco;
        public bool Aperta => !InGioco;

        public float TimeScaleDaRipristinare { get; private set; } = 1f;
        public CursorLockMode CursoreDaRipristinare { get; private set; } = CursorLockMode.None;
        public bool CursoreVisibileDaRipristinare { get; private set; } = true;

        /// <summary>Dal gioco a una schermata, ricordando tempo e cursore; falso se si sta già giocando a schermate aperte.</summary>
        public bool Apri(SchermataGioco schermata, float timeScale, CursorLockMode cursore, bool cursoreVisibile)
        {
            if (!InGioco || schermata == SchermataGioco.Gioco) return false;
            Schermata = schermata;
            Precedente = SchermataGioco.Gioco;
            TimeScaleDaRipristinare = timeScale;
            CursoreDaRipristinare = cursore;
            CursoreVisibileDaRipristinare = cursoreVisibile;
            return true;
        }

        /// <summary>Da una schermata a un'altra (pausa ↔ opzioni ↔ mappa), ricordando da dove si è partiti.</summary>
        public bool VaiA(SchermataGioco schermata)
        {
            if (!Aperta || schermata == Schermata || schermata == SchermataGioco.Gioco) return false;
            Precedente = Schermata;
            Schermata = schermata;
            return true;
        }

        /// <summary>Torna di un livello: da opzioni o mappa alla schermata di prima, dalla pausa al gioco.</summary>
        public bool Indietro(out SchermataGioco adesso)
        {
            adesso = Schermata;
            if (!Aperta) return false;
            Schermata = Precedente;
            Precedente = SchermataGioco.Gioco;
            adesso = Schermata;
            return true;
        }

        /// <summary>Chiude tutto e torna al gioco, ridando i valori da rimettere; falso se si stava già giocando.</summary>
        public bool Chiudi(out RipristinoInterfaccia ripristino)
        {
            if (!Aperta)
            {
                ripristino = default;
                return false;
            }
            Schermata = SchermataGioco.Gioco;
            Precedente = SchermataGioco.Gioco;
            ripristino = new RipristinoInterfaccia(TimeScaleDaRipristinare, CursoreDaRipristinare, CursoreVisibileDaRipristinare);
            return true;
        }
    }
}
