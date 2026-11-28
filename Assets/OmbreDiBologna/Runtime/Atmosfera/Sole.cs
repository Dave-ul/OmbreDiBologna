using System;
using System.Globalization;
using UnityEngine;

namespace OmbreDiBologna
{
    public enum Stagione
    {
        Inverno,
        Primavera,
        Estate,
        Autunno,
    }

    /// <summary>
    /// Dal giorno del calendario giuliano (quello in uso nel 1506) al giorno dell'anno solare: nel Cinquecento il giuliano
    /// è dieci giorni indietro, e il sole e le stagioni seguono il gregoriano equivalente.
    /// </summary>
    public static class CalendarioSolare
    {
        /// <summary>Primi giorni (dell'anno gregoriano) di primavera, estate, autunno e inverno astronomici: 21/3, 21/6, 23/9, 21/12.</summary>
        const int InizioPrimavera = 80;
        const int InizioEstate = 172;
        const int InizioAutunno = 266;
        const int InizioInverno = 355;

        static readonly JulianCalendar Giuliano = new();

        public static int GiornoDellAnno(DataStorica data)
        {
            if (data.Vuota) throw new ArgumentException("Serve un giorno: la data è vuota.", nameof(data));
            return new DateTime(data.Anno, data.Mese, data.Giorno, Giuliano).DayOfYear;
        }

        public static Stagione StagioneDi(DataStorica data)
        {
            var giorno = GiornoDellAnno(data);
            if (giorno >= InizioInverno || giorno < InizioPrimavera) return Stagione.Inverno;
            if (giorno < InizioEstate) return Stagione.Primavera;
            return giorno < InizioAutunno ? Stagione.Estate : Stagione.Autunno;
        }
    }

    /// <summary>Sole visto da Bologna: elevazione sull'orizzonte e azimut da nord in senso orario, in gradi.</summary>
    public readonly struct PosizioneSole
    {
        const float GiorniInUnAnno = 365.2422f;
        /// <summary>Giorni dal solstizio d'inverno (21 dicembre) al 1° gennaio, per la declinazione.</summary>
        const int GiorniDalSolstizio = 10;
        const float GradiPerOra = 15f;
        const float Mezzogiorno = 12f;
        const float AngoloGiro = 360f;

        public readonly float Elevazione;
        public readonly float Azimut;

        public PosizioneSole(float elevazione, float azimut)
        {
            Elevazione = elevazione;
            Azimut = azimut;
        }

        /// <summary>All'ora solare vera <paramref name="ora"/> (12 = sole a sud) del giorno dell'anno solare dato.</summary>
        public static PosizioneSole Calcola(int giornoDellAnno, float ora, float latitudine, float obliquita)
        {
            var declinazione = -obliquita * Mathf.Deg2Rad * Mathf.Cos(2f * Mathf.PI * (giornoDellAnno + GiorniDalSolstizio) / GiorniInUnAnno);
            var angoloOrario = (ora - Mezzogiorno) * GradiPerOra * Mathf.Deg2Rad;
            var fi = latitudine * Mathf.Deg2Rad;
            var senoElevazione = Mathf.Sin(fi) * Mathf.Sin(declinazione) + Mathf.Cos(fi) * Mathf.Cos(declinazione) * Mathf.Cos(angoloOrario);
            var elevazione = Mathf.Asin(Mathf.Clamp(senoElevazione, -1f, 1f));
            var est = -Mathf.Sin(angoloOrario) * Mathf.Cos(declinazione);
            var nord = Mathf.Sin(declinazione) * Mathf.Cos(fi) - Mathf.Cos(declinazione) * Mathf.Sin(fi) * Mathf.Cos(angoloOrario);
            var azimut = Mathf.Repeat(Mathf.Atan2(est, nord) * Mathf.Rad2Deg, AngoloGiro);
            return new PosizioneSole(elevazione * Mathf.Rad2Deg, azimut);
        }

        /// <summary>Verso il sole nella scena: x est, y su, z nord.</summary>
        public Vector3 Direzione
        {
            get
            {
                var elevazione = Elevazione * Mathf.Deg2Rad;
                var azimut = Azimut * Mathf.Deg2Rad;
                var piano = Mathf.Cos(elevazione);
                return new Vector3(piano * Mathf.Sin(azimut), Mathf.Sin(elevazione), piano * Mathf.Cos(azimut));
            }
        }
    }
}
