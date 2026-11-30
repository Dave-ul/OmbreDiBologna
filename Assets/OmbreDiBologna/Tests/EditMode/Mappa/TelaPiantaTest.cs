using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// La tela su cui il builder dipingerà la pianta antica: pixel Color32 e primitive di disegno pure (linea spessa,
    /// poligono pieno, tratteggio diagonale dentro il poligono, cerchio), che non escono mai dai bordi.
    /// </summary>
    public class TelaPiantaTest
    {
        static readonly Color32 Carta = new(232, 220, 192, 255);
        static readonly Color32 Inchiostro = new(43, 33, 24, 255);

        static TelaPianta Tela(int lato = 24) => new(lato, lato);

        static List<Vector2> Quadrato(float da, float a) => new()
        {
            new Vector2(da, da), new Vector2(a, da), new Vector2(a, a), new Vector2(da, a),
        };

        [Test]
        public void DimensioniSbagliate_Errore()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new TelaPianta(0, 10));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TelaPianta(10, -2));
        }

        [Test]
        public void Riempi_ColoraTuttiIPixel()
        {
            var tela = Tela();
            tela.Riempi(Carta);
            Assert.AreEqual(24 * 24, tela.Pixel.Length);
            for (var y = 0; y < 24; y += 7)
                for (var x = 0; x < 24; x += 7)
                    Assert.AreEqual(Carta, tela.Leggi(x, y), $"pixel {x},{y}");
        }

        [Test]
        public void Linea_ColoraLungoIlSegmentoENonIntorno()
        {
            var tela = Tela();
            tela.Linea(new Vector2(2f, 5f), new Vector2(18f, 5f), 1.2f, Inchiostro);
            Assert.AreEqual(Inchiostro, tela.Leggi(2, 5), "il capo");
            Assert.AreEqual(Inchiostro, tela.Leggi(10, 5), "il mezzo");
            Assert.AreNotEqual(Inchiostro, tela.Leggi(10, 9), "lontano dalla linea");
        }

        [Test]
        public void Linea_CheEsceDaiBordi_NonEsceDallaTela()
        {
            var tela = Tela();
            Assert.DoesNotThrow(() => tela.Linea(new Vector2(-40f, -40f), new Vector2(5f, 5f), 3f, Inchiostro));
            Assert.AreEqual(Inchiostro, tela.Leggi(4, 4), "il pezzo dentro la tela si disegna");
            Assert.DoesNotThrow(() => tela.Linea(new Vector2(20f, 20f), new Vector2(200f, 200f), 2f, Inchiostro));
        }

        [Test]
        public void Poligono_RiempieDentroENonFuori()
        {
            var tela = Tela();
            tela.Poligono(Quadrato(3f, 15f), Inchiostro);
            Assert.AreEqual(Inchiostro, tela.Leggi(8, 8), "dentro");
            Assert.AreEqual(Inchiostro, tela.Leggi(4, 14), "dentro, vicino allo spigolo");
            Assert.AreNotEqual(Inchiostro, tela.Leggi(20, 8), "fuori");
            Assert.AreNotEqual(Inchiostro, tela.Leggi(8, 1), "fuori, sotto");
        }

        [Test]
        public void Poligono_CheEsceDaiBordi_NonEsceDallaTela()
        {
            var tela = Tela();
            var grande = new List<Vector2>
            {
                new(-30f, -30f), new(40f, -30f), new(40f, 40f), new(-30f, 40f),
            };
            Assert.DoesNotThrow(() => tela.Poligono(grande, Inchiostro));
            Assert.AreEqual(Inchiostro, tela.Leggi(0, 0));
            Assert.AreEqual(Inchiostro, tela.Leggi(23, 23));
        }

        [Test]
        public void Poligono_ConMenoDiTreVertici_NonDisegna()
        {
            var tela = Tela();
            tela.Poligono(new List<Vector2> { new(2f, 2f), new(20f, 20f) }, Inchiostro);
            Assert.AreNotEqual(Inchiostro, tela.Leggi(10, 10));
        }

        [Test]
        public void Tratteggio_DiagonaliDentroIlPoligonoENonFuori()
        {
            var tela = Tela(24);
            const float Passo = 6f;
            const float Spessore = 2f;
            tela.Tratteggio(Quadrato(0f, 20f), Passo, Spessore, Inchiostro);
            Assert.AreEqual(Inchiostro, tela.Leggi(0, 0), "0 + 0 cade nella banda");
            Assert.AreEqual(Inchiostro, tela.Leggi(0, 1), "1 cade ancora nella banda");
            Assert.AreNotEqual(Inchiostro, tela.Leggi(0, 2), "2 è nel vuoto tra due diagonali");
            Assert.AreEqual(Inchiostro, tela.Leggi(6, 0), "la diagonale torna ogni passo");
            Assert.AreNotEqual(Inchiostro, tela.Leggi(10, 10), "dentro il poligono ma fuori dalla banda");
            Assert.AreNotEqual(Inchiostro, tela.Leggi(21, 10), "fuori dal poligono");
        }

        [Test]
        public void Tratteggio_FuoriDallaTela_NonDisegna()
        {
            var tela = Tela();
            var lontano = new List<Vector2>
            {
                new(100f, 100f), new(140f, 100f), new(140f, 140f), new(100f, 140f),
            };
            Assert.DoesNotThrow(() => tela.Tratteggio(lontano, 4f, 1f, Inchiostro));
            for (var y = 0; y < 24; y++)
                for (var x = 0; x < 24; x++)
                    Assert.AreNotEqual(Inchiostro, tela.Leggi(x, y));
        }

        [Test]
        public void Cerchio_RiempieDentroENonFuori()
        {
            var tela = Tela();
            tela.Cerchio(new Vector2(12f, 12f), 4f, Inchiostro);
            Assert.AreEqual(Inchiostro, tela.Leggi(12, 12), "il centro");
            Assert.AreEqual(Inchiostro, tela.Leggi(12, 10), "dentro");
            Assert.AreNotEqual(Inchiostro, tela.Leggi(12, 18), "fuori");
            Assert.AreNotEqual(Inchiostro, tela.Leggi(20, 12), "fuori");
        }

        [Test]
        public void SpessoriNonPositivi_Errore()
        {
            var tela = Tela();
            Assert.Throws<ArgumentOutOfRangeException>(() => tela.Linea(Vector2.zero, Vector2.one, 0f, Inchiostro));
            Assert.Throws<ArgumentOutOfRangeException>(() => tela.Tratteggio(Quadrato(1f, 5f), 0f, 1f, Inchiostro));
            Assert.Throws<ArgumentOutOfRangeException>(() => tela.Cerchio(Vector2.zero, -1f, Inchiostro));
        }
    }
}
