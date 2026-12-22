using System;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Scelta deterministica della figura dal ruolo e dal seme: stesso seme uguale figura, ruoli di folla vari
    /// (pelle, capelli, acconciatura, copricapo, veste), i ruoli storici e le guardie hanno regole fisse.
    /// Colori solo dalla palette di <see cref="ConfigFigure"/> (palette del 9.1 e tinture dell'epoca).
    /// </summary>
    public static class SceltaFigura
    {
        public const string BaseMaschile = "Quaternius/Personaggi/Base/Superhero_Male_FullBody.fbx";
        public const string BaseFemminile = "Quaternius/Personaggi/Base/Superhero_Female_FullBody.fbx";
        public const string AbitoMaschile = "Quaternius/Personaggi/Outfits/Male_Peasant.fbx";
        public const string AbitoFemminile = "Quaternius/Personaggi/Outfits/Female_Peasant.fbx";
        public const string CapelliCorti = "Quaternius/Personaggi/Acconciature/Hair_SimpleParted.fbx";
        public const string CapelliRasati = "Quaternius/Personaggi/Acconciature/Hair_Buzzed.fbx";
        public const string CapelliLunghi = "Quaternius/Personaggi/Acconciature/Hair_Long.fbx";
        public const string CapelliRaccolti = "Quaternius/Personaggi/Acconciature/Hair_Buns.fbx";
        public const string Barba = "Quaternius/Personaggi/Acconciature/Hair_Beard.fbx";

        /// <summary>Pezzi esterni che nessuna figura del 1506 può indossare (nessuna saga moderna).</summary>
        public static readonly string[] PezziVietati = { "Head_Hood", "Pauldron", "Bracer", "Kneepad", "Blade" };

        static ConfigFigure predefinita;

        public static DescrizioneFigura Di(RuoloFigura ruolo, int seme) =>
            Di(ruolo, seme, predefinita ??= ConfigFigure.Predefinita());

        public static DescrizioneFigura Di(RuoloFigura ruolo, int seme, ConfigFigure config)
        {
            var dado = new Dado(seme, ruolo);
            var d = Base(ruolo, config);
            switch (ruolo)
            {
                case RuoloFigura.Lucio:
                    Lucio(d, config);
                    break;
                case RuoloFigura.Nerina:
                    Nerina(d, config);
                    break;
                case RuoloFigura.GuardiaOrdine:
                    Guardia(d, config, dado, false);
                    break;
                case RuoloFigura.Capitano:
                    Guardia(d, config, dado, true);
                    break;
                case RuoloFigura.UomoPagato:
                    UomoPagato(d, config, dado);
                    break;
                case RuoloFigura.Papa:
                    Papa(d, config, dado);
                    break;
                case RuoloFigura.Michelangelo:
                    Michelangelo(d, config, dado);
                    break;
                case RuoloFigura.Marescotti:
                case RuoloFigura.Gentiluomo:
                case RuoloFigura.Notaio:
                case RuoloFigura.Mercante:
                    Signore(d, config, dado, ruolo);
                    break;
                case RuoloFigura.Cantastorie:
                    Cantastorie(d, config, dado);
                    break;
                case RuoloFigura.Popolano:
                    Popolano(d, config, dado);
                    break;
                case RuoloFigura.Popolana:
                    Popolana(d, config, dado);
                    break;
                case RuoloFigura.Anziano:
                    Anziano(d, config, dado);
                    break;
                case RuoloFigura.Anziana:
                    Anziana(d, config, dado);
                    break;
                case RuoloFigura.MestiereMercato:
                    MestiereMercato(d, config, dado);
                    break;
                case RuoloFigura.MestiereCanali:
                    MestiereCanali(d, config, dado);
                    break;
                case RuoloFigura.Demolitore:
                    Demolitore(d, config, dado);
                    break;
                case RuoloFigura.Compagnia:
                    Compagnia(d, config, dado);
                    break;
                case RuoloFigura.Serva:
                    Serva(d, config, dado);
                    break;
                default:
                    Popolano(d, config, dado);
                    break;
            }
            if (d.CalzeSecondaria.a == 0) d.CalzeSecondaria = d.Calze;
            d.Macchie = new[] { config.Guado, config.Robbia, config.Guaderella };
            return d;
        }

        static DescrizioneFigura Base(RuoloFigura ruolo, ConfigFigure c)
        {
            var d = new DescrizioneFigura
            {
                Ruolo = ruolo,
                CorpoBase = BaseMaschile,
                Abito = AbitoMaschile,
                Acconciatura = CapelliCorti,
                Calze = c.CalzeScure,
                Scarpe = c.ScarpeMarrone,
                Grembiule = c.BiancoSporco,
                Cuoio = c.Cuoio,
                Oro = c.Oro,
                Bianco = c.BiancoSporco,
                Altezza = c.AltezzaDi(ruolo),
                Corporatura = 1f,
                Pelle = c.Pelli[0],
                Capelli = c.Capelli[0],
                BarbaColore = c.Capelli[0],
                Veste = c.Vesti[4],
                VesteSecondaria = c.Vesti[6],
                Cappello = c.Vesti[4],
                Mantello = c.Vesti[6],
                Stemma = c.StemmaOrdine,
                Fascia = c.Guaderella,
                Pennacchio = c.Robbia,
            };
            return d;
        }

        static void Maschio(DescrizioneFigura d, ConfigFigure c)
        {
            d.Corpo = CorpoFigura.Maschio;
            d.CorpoBase = BaseMaschile;
            d.Abito = AbitoMaschile;
        }

        static void Femmina(DescrizioneFigura d, ConfigFigure c)
        {
            d.Corpo = CorpoFigura.Femmina;
            d.CorpoBase = BaseFemminile;
            d.Abito = AbitoFemminile;
        }

        static void Lucio(DescrizioneFigura d, ConfigFigure c)
        {
            Maschio(d, c);
            d.Pelle = c.Pelli[0];
            d.Capelli = c.Capelli[0];
            d.BarbaColore = c.Capelli[0];
            d.Veste = c.Robbia;
            d.VesteSecondaria = c.Terra;
            d.Cappello = c.Robbia;
            d.Mantello = c.Guado;
            d.Acconciatura = CapelliCorti;
            d.Altezza = c.AltezzaLucio;
            d.Capi.Add(CapoFigura.MantelloCorto);
            d.Capi.Add(CapoFigura.BerrettaTagliere);
        }

        static void Nerina(DescrizioneFigura d, ConfigFigure c)
        {
            Femmina(d, c);
            d.Pelle = c.Pelli[0];
            d.Capelli = c.Capelli[1];
            d.BarbaColore = c.Capelli[1];
            d.Veste = c.VesteNerina;
            d.VesteSecondaria = c.CorpettoNerina;
            d.Grembiule = c.BiancoSporco;
            d.Cappello = c.BiancoSporco;
            d.Mantello = c.Vesti[4];
            d.Acconciatura = CapelliLunghi;
            d.Altezza = c.AltezzaNerina;
            d.ManiTinte = true;
            d.Capi.Add(CapoFigura.GonnaLunga);
            d.Capi.Add(CapoFigura.Grembiule);
            d.Capi.Add(CapoFigura.Cuffia);
        }

        static void Guardia(DescrizioneFigura d, ConfigFigure c, Dado dado, bool capitano)
        {
            Maschio(d, c);
            d.Pelle = c.Pelli[1];
            d.Capelli = c.Capelli[2];
            d.BarbaColore = c.BarbaScura;
            d.Veste = c.DivisaPrima;
            d.VesteSecondaria = c.DivisaSeconda;
            d.Cappello = capitano ? c.DivisaPrima : c.StemmaOrdine;
            d.Mantello = c.DivisaPrima;
            d.Stemma = c.StemmaOrdine;
            d.Acconciatura = CapelliCorti;
            d.Capi.Add(CapoFigura.TabarroPartito);
            d.Capi.Add(CapoFigura.StemmaPetto);
            d.Capi.Add(CapoFigura.BerrettaMorbida);
            if (capitano)
            {
                d.Capi.Add(CapoFigura.Fascia);
                d.Fascia = c.Guado;
                d.Capi.Add(CapoFigura.Pennacchio);
            }
            d.Altezza = capitano ? c.AltezzaCapitano : c.AltezzaUomo;
            d.Corporatura = capitano ? c.CorporaturaForte : 1f;
            if (!capitano) d.Altezza += dado.Tra(3) == 0 ? 0.02f : 0f;
        }

        static void UomoPagato(DescrizioneFigura d, ConfigFigure c, Dado dado)
        {
            Maschio(d, c);
            d.Pelle = dado.Colore(c.Pelli);
            d.Capelli = dado.Colore(c.Capelli);
            d.BarbaColore = dado.Si(2) ? d.Capelli : c.BarbaScura;
            d.Veste = dado.Colore(c.Vesti, 3);
            d.VesteSecondaria = dado.Colore(c.Vesti, 3);
            d.Cappello = dado.Colore(c.Vesti, 3);
            d.Mantello = dado.Colore(c.Vesti, 3);
            d.Calze = c.CalzeScure;
            d.Capi.Add(dado.Si(2) ? CapoFigura.BerrettaTagliere : CapoFigura.BerrettaMorbida);
            if (dado.Si(2)) d.Capi.Add(CapoFigura.MantelloCorto);
            if (dado.Si(3))
            {
                d.Acconciatura = CapelliLunghi;
                d.Barba = Barba;
            }
            else if (dado.Si(2)) d.Acconciatura = CapelliRasati;
            d.Altezza += dado.Fra() * 0.05f - 0.02f;
        }

        static void Papa(DescrizioneFigura d, ConfigFigure c, Dado dado)
        {
            Maschio(d, c);
            d.Pelle = c.Pelli[0];
            d.Capelli = c.CapelliGrigi;
            d.Barba = string.Empty; // Giulio II senza barba nel novembre 1506: la portò dal 1510 al marzo 1512.
            d.Acconciatura = CapelliCorti;
            d.Veste = c.BiancoPapa;
            d.VesteSecondaria = c.BiancoPapa;
            d.Cappello = c.RossoPapa;
            d.Mantello = c.RossoPapa;
            d.Capi.Add(CapoFigura.VesteLungaMaschile);
            d.Capi.Add(CapoFigura.Mozzetta);
            d.Capi.Add(CapoFigura.Camauro);
            d.Altezza = c.AltezzaPapa;
        }

        static void Michelangelo(DescrizioneFigura d, ConfigFigure c, Dado dado)
        {
            Maschio(d, c);
            d.Pelle = c.Pelli[1];
            d.Capelli = c.Capelli[2];
            d.Barba = Barba;
            d.BarbaColore = c.BarbaScura;
            d.Acconciatura = CapelliRasati;
            d.Veste = c.Vesti[4];
            d.VesteSecondaria = c.Vesti[6];
            d.Grembiule = c.Vesti[7];
            d.Cappello = c.Vesti[6];
            d.Capi.Add(CapoFigura.BerrettaMorbida);
            d.Capi.Add(CapoFigura.Grembiule);
            d.Altezza = c.AltezzaMichelangelo;
        }

        static void Signore(DescrizioneFigura d, ConfigFigure c, Dado dado, RuoloFigura ruolo)
        {
            Maschio(d, c);
            d.Pelle = dado.Si(2) ? c.Pelli[0] : c.Pelli[1];
            d.Capelli = dado.Si(2) ? c.Capelli[1] : c.Capelli[0];
            d.BarbaColore = c.BarbaScura;
            d.Acconciatura = CapelliLunghi;
            if (dado.Si(2)) d.Barba = Barba;
            d.Altezza = c.AltezzaUomo + (ruolo == RuoloFigura.Marescotti ? 0.02f : 0f);
            switch (ruolo)
            {
                case RuoloFigura.Marescotti:
                    d.Veste = c.Robbia;
                    d.VesteSecondaria = c.Oro;
                    d.Cappello = c.Robbia;
                    break;
                case RuoloFigura.Notaio:
                    d.Veste = c.Vesti[10];
                    d.VesteSecondaria = c.Cuoio;
                    d.Cappello = c.Vesti[10];
                    break;
                case RuoloFigura.Mercante:
                    d.Veste = c.Vesti[9];
                    d.VesteSecondaria = c.Guaderella;
                    d.Cappello = c.Vesti[9];
                    break;
                default:
                    d.Veste = c.Guado;
                    d.VesteSecondaria = c.Guaderella;
                    d.Cappello = c.Guado;
                    break;
            }
            d.Mantello = d.Veste;
            d.Capi.Add(CapoFigura.VesteLungaMaschile);
            d.Capi.Add(CapoFigura.ManichePendenti);
            d.Capi.Add(CapoFigura.BerrettaTagliere);
        }

        static void Cantastorie(DescrizioneFigura d, ConfigFigure c, Dado dado)
        {
            Maschio(d, c);
            d.Pelle = dado.Colore(c.Pelli);
            d.Capelli = dado.Colore(c.Capelli);
            d.BarbaColore = d.Capelli;
            d.Veste = dado.Si(2) ? c.Robbia : c.Guaderella;
            d.VesteSecondaria = dado.Si(2) ? c.Guaderella : c.Guado;
            d.Cappello = c.Vesti[9];
            d.Mantello = c.Vesti[6];
            d.Capi.Add(CapoFigura.CappelloPaglia);
            d.Capi.Add(CapoFigura.FaldaCappello);
            d.Capi.Add(CapoFigura.MantelloCorto);
            d.Acconciatura = dado.Si(2) ? CapelliLunghi : CapelliCorti;
            if (dado.Si(2)) d.Barba = Barba;
            d.Altezza += dado.Fra() * 0.04f - 0.02f;
        }

        static void Popolano(DescrizioneFigura d, ConfigFigure c, Dado dado)
        {
            Maschio(d, c);
            VestiComuni(d, c, dado);
            d.Acconciatura = dado.Tra(3) switch { 0 => CapelliCorti, 1 => CapelliRasati, _ => CapelliLunghi };
            if (dado.Si(3)) d.Barba = Barba;
            if (dado.Si(3)) d.Capi.Add(CapoFigura.BerrettaMorbida);
            else if (dado.Si(3)) d.Capi.Add(CapoFigura.BerrettaTagliere);
            if (dado.Si(5)) d.Capi.Add(CapoFigura.MantelloCorto);
            if (dado.Si(4)) d.Capi.Add(CapoFigura.Grembiule);
            d.Altezza += dado.Fra() * 0.08f - 0.04f;
            d.Corporatura = 0.95f + dado.Fra() * 0.1f;
        }

        static void Popolana(DescrizioneFigura d, ConfigFigure c, Dado dado)
        {
            Femmina(d, c);
            VestiComuni(d, c, dado);
            d.Acconciatura = dado.Si(2) ? CapelliLunghi : CapelliRaccolti;
            d.Capi.Add(CapoFigura.GonnaLunga);
            if (dado.Si(2)) d.Capi.Add(CapoFigura.Cuffia);
            else if (dado.Si(2)) d.Capi.Add(CapoFigura.VeloSpalle);
            if (dado.Si(2)) d.Capi.Add(CapoFigura.Grembiule);
            d.Altezza += dado.Fra() * 0.06f - 0.03f;
        }

        static void Anziano(DescrizioneFigura d, ConfigFigure c, Dado dado)
        {
            Maschio(d, c);
            VestiComuni(d, c, dado);
            d.Capelli = c.CapelliGrigi;
            d.BarbaColore = c.CapelliGrigi;
            d.Acconciatura = CapelliCorti;
            if (dado.Si(2)) d.Barba = Barba;
            if (dado.Si(2))
            {
                d.Capi.Add(CapoFigura.CappelloPaglia);
                d.Capi.Add(CapoFigura.FaldaCappello);
            }
            else if (dado.Si(2)) d.Capi.Add(CapoFigura.BerrettaMorbida);
            if (dado.Si(2)) d.Capi.Add(CapoFigura.MantelloCorto);
            d.Altezza = c.AltezzaAnziano + dado.Fra() * 0.04f - 0.02f;
        }

        static void Anziana(DescrizioneFigura d, ConfigFigure c, Dado dado)
        {
            Femmina(d, c);
            VestiComuni(d, c, dado);
            d.Capelli = c.CapelliGrigi;
            d.BarbaColore = c.CapelliGrigi;
            d.Acconciatura = CapelliRaccolti;
            d.Capi.Add(CapoFigura.GonnaLunga);
            d.Capi.Add(dado.Si(2) ? CapoFigura.Cuffia : CapoFigura.VeloSpalle);
            if (dado.Si(2)) d.Capi.Add(CapoFigura.Grembiule);
            d.Altezza = c.AltezzaAnziana + dado.Fra() * 0.04f - 0.02f;
        }

        static void MestiereMercato(DescrizioneFigura d, ConfigFigure c, Dado dado)
        {
            if (dado.Si(3))
            {
                Femmina(d, c);
                VestiComuni(d, c, dado);
                d.Acconciatura = CapelliRaccolti;
                d.Capi.Add(CapoFigura.GonnaLunga);
                d.Capi.Add(CapoFigura.Grembiule);
                d.Capi.Add(CapoFigura.Cuffia);
                d.Altezza = c.AltezzaDonna + dado.Fra() * 0.04f - 0.02f;
                return;
            }
            Maschio(d, c);
            VestiComuni(d, c, dado);
            d.Capi.Add(CapoFigura.Grembiule);
            d.Capi.Add(dado.Si(2) ? CapoFigura.BerrettaMorbida : CapoFigura.CappelloPaglia);
            if (d.HaCapo(CapoFigura.CappelloPaglia)) d.Capi.Add(CapoFigura.FaldaCappello);
            d.Acconciatura = dado.Si(2) ? CapelliCorti : CapelliRasati;
            d.Altezza += dado.Fra() * 0.06f - 0.03f;
        }

        static void MestiereCanali(DescrizioneFigura d, ConfigFigure c, Dado dado)
        {
            Maschio(d, c);
            d.Pelle = dado.Colore(c.Pelli);
            d.Capelli = dado.Colore(c.Capelli);
            d.BarbaColore = d.Capelli;
            d.Veste = dado.Si(2) ? c.Guado : c.Vesti[4];
            d.VesteSecondaria = c.Terra;
            d.Cappello = c.Vesti[3];
            d.Mantello = c.Vesti[4];
            d.Grembiule = c.Guado;
            d.Capi.Add(CapoFigura.Grembiule);
            d.Capi.Add(CapoFigura.CappelloPaglia);
            d.Capi.Add(CapoFigura.FaldaCappello);
            if (dado.Si(2))
            {
                d.ManiTinte = true;
                d.Acconciatura = CapelliLunghi;
                d.Barba = Barba;
            }
            d.Altezza += dado.Fra() * 0.06f - 0.03f;
            d.Corporatura = 0.98f + dado.Fra() * 0.08f;
            d.Calze = dado.Si(3) ? c.Vesti[8] : c.CalzeScure;
            d.CalzeSecondaria = d.Calze;
        }

        static void Demolitore(DescrizioneFigura d, ConfigFigure c, Dado dado)
        {
            Maschio(d, c);
            d.Pelle = dado.Colore(c.Pelli);
            d.Capelli = dado.Colore(c.Capelli);
            d.BarbaColore = d.Capelli;
            d.Veste = dado.Si(2) ? c.Vesti[5] : c.Vesti[4];
            d.VesteSecondaria = c.Vesti[8];
            d.Cappello = c.Vesti[8];
            d.Mantello = c.Vesti[4];
            d.Capi.Add(CapoFigura.BerrettaMorbida);
            if (dado.Si(2)) d.Capi.Add(CapoFigura.Grembiule);
            d.Acconciatura = CapelliCorti;
            if (dado.Si(2)) d.Barba = Barba;
            d.Altezza += dado.Fra() * 0.06f - 0.02f;
            d.Corporatura = c.CorporaturaForte + dado.Fra() * 0.04f;
        }

        static void Compagnia(DescrizioneFigura d, ConfigFigure c, Dado dado)
        {
            if (dado.Si(4)) Femmina(d, c); else Maschio(d, c);
            d.Pelle = dado.Colore(c.Pelli);
            d.Capelli = dado.Colore(c.Capelli);
            d.BarbaColore = d.Capelli;
            d.Veste = dado.Si(2) ? c.Guado : c.Vesti[10];
            d.VesteSecondaria = c.BiancoSporco;
            d.Cappello = d.Veste;
            d.Mantello = d.Veste;
            d.Stemma = c.Guado;
            d.Capi.Add(CapoFigura.MantelloCorto);
            d.Capi.Add(CapoFigura.BerrettaTagliere);
            if (d.Corpo == CorpoFigura.Femmina)
            {
                d.Acconciatura = CapelliRaccolti;
                d.Capi.Add(CapoFigura.GonnaLunga);
                d.Altezza = c.AltezzaDonna + dado.Fra() * 0.04f - 0.02f;
            }
            else
            {
                d.Acconciatura = dado.Si(2) ? CapelliCorti : CapelliLunghi;
                d.Altezza += dado.Fra() * 0.06f - 0.02f;
            }
        }

        static void Serva(DescrizioneFigura d, ConfigFigure c, Dado dado)
        {
            Femmina(d, c);
            VestiComuni(d, c, dado);
            d.Acconciatura = dado.Si(2) ? CapelliRaccolti : CapelliLunghi;
            d.Capi.Add(CapoFigura.GonnaLunga);
            d.Capi.Add(CapoFigura.Grembiule);
            d.Capi.Add(CapoFigura.Cuffia);
            d.Grembiule = c.BiancoSporco;
            d.Cappello = c.BiancoSporco;
            d.Altezza = c.AltezzaDonna + dado.Fra() * 0.04f - 0.02f;
            d.Corporatura = c.CorporaturaSnella;
        }

        static void VestiComuni(DescrizioneFigura d, ConfigFigure c, Dado dado)
        {
            d.Pelle = dado.Colore(c.Pelli);
            d.Capelli = dado.Colore(c.Capelli);
            d.BarbaColore = dado.Si(2) ? d.Capelli : c.BarbaScura;
            d.Veste = dado.Colore(c.Vesti);
            d.VesteSecondaria = dado.Colore(c.Vesti);
            d.Cappello = dado.Colore(c.Vesti);
            d.Mantello = dado.Colore(c.Vesti);
            d.Grembiule = dado.Si(2) ? c.BiancoSporco : c.Vesti[7];
            d.Calze = dado.Si(3) ? c.CalzeScure : dado.Colore(c.Vesti);
            if (dado.Si(4)) d.CalzeSecondaria = dado.Colore(c.Vesti);
            d.Scarpe = c.ScarpeMarrone;
        }

        /// <summary>Generatore deterministico piccolo: stesso seme e ruolo danno sempre la stessa sequenza.</summary>
        struct Dado
        {
            uint stato;
            public Dado(int seme, RuoloFigura ruolo)
            {
                stato = (uint)seme * 747796405u + (uint)((int)ruolo + 1) * 2891336453u + 0x9E3779B9u;
                if (stato == 0) stato = 1u;
                Prossimo(); Prossimo();
            }
            public uint Prossimo()
            {
                stato ^= stato << 13;
                stato ^= stato >> 17;
                stato ^= stato << 5;
                return stato;
            }
            public int Tra(int massimo) => massimo <= 1 ? 0 : (int)(Prossimo() % (uint)massimo);
            public bool Si(int probabilita) => Tra(probabilita) == 0;
            public float Fra() => (Prossimo() & 0xFFFFFF) / (float)0x1000000;
            public Color32 Colore(Color32[] colori) => colori[Tra(colori.Length)];
            public Color32 Colore(Color32[] colori, int da) => colori[da + Tra(colori.Length - da)];
        }
    }
}
