using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>Il perno che guida un osso: riposo, rotazione di 30 gradi e figure inclinate, sdraiate o scalate in Y.</summary>
    public class OssaDaPerniTest
    {
        const float Tolleranza = 0.05f;

        [Test]
        public void PernoFermo_OssoFermoNellaPosaDiRiposo()
        {
            var perno = Quaternion.Euler(12f, 37f, -8f);
            var osso = Quaternion.Euler(-20f, 15f, 40f);
            var scarto = PernoOsso.Scarto(perno, osso);
            Assert.That(Quaternion.Angle(osso, PernoOsso.Ruota(perno, scarto)), Is.LessThan(Tolleranza));
        }

        [Test]
        public void PernoRuotatoDi30GradiAttornoAX_OssoRuotaDi30Gradi_AncheConLaRadiceGirata()
        {
            foreach (var radice in new[] { Quaternion.identity, Quaternion.Euler(0f, 45f, 0f), Quaternion.Euler(20f, 70f, -15f) })
            {
                var pernoRiposo = radice * Quaternion.Euler(5f, 10f, 0f);
                var ossoRiposo = radice * Quaternion.Euler(-10f, 25f, 15f);
                var scarto = PernoOsso.Scarto(pernoRiposo, ossoRiposo);
                var pernoDopo = pernoRiposo * Quaternion.Euler(30f, 0f, 0f);
                var ossoDopo = PernoOsso.Ruota(pernoDopo, scarto);
                var atteso = pernoDopo * Quaternion.Inverse(pernoRiposo) * ossoRiposo;
                Assert.That(Quaternion.Angle(atteso, ossoDopo), Is.LessThan(Tolleranza), $"radice {radice.eulerAngles}");
            }
        }

        [Test]
        public void FiguraInclinataSdraiataEScalataInY_LossoSegueIlPerno()
        {
            var radice = new GameObject("radice");
            try
            {
                radice.transform.SetPositionAndRotation(new Vector3(3f, 2f, -1f), Quaternion.Euler(0f, 45f, 0f));
                radice.transform.localScale = new Vector3(1f, 0.7f, 1f);
                var perno = new GameObject("perno").transform;
                perno.SetParent(radice.transform, false);
                perno.localRotation = Quaternion.Euler(10f, 20f, 30f);
                var osso = new GameObject("osso").transform;
                osso.SetParent(radice.transform, false);
                osso.localRotation = Quaternion.Euler(-15f, 5f, 25f);
                var guida = radice.AddComponent<OssaDaPerni>();
                var riposoPerno = perno.rotation;
                var riposoOsso = osso.rotation;
                guida.Imposta(new[]
                {
                    new OssaDaPerni.Coppia
                    {
                        Perno = perno, Osso = osso, Scarto = PernoOsso.Scarto(riposoPerno, riposoOsso),
                    },
                });
                var late = typeof(OssaDaPerni).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
                late.Invoke(guida, null);
                Assert.That(Quaternion.Angle(riposoOsso, osso.rotation), Is.LessThan(Tolleranza), "riposo");

                perno.localRotation = perno.localRotation * Quaternion.Euler(30f, 0f, 0f);
                late.Invoke(guida, null);
                var atteso = perno.rotation * Quaternion.Inverse(riposoPerno) * riposoOsso;
                Assert.That(Quaternion.Angle(atteso, osso.rotation), Is.LessThan(Tolleranza), "dopo 30 gradi");
            }
            finally
            {
                Object.DestroyImmediate(radice);
            }
        }

        [Test]
        public void Aggiungi_FissaLoScartoAllaPosaCorrente()
        {
            var radice = new GameObject("radice");
            try
            {
                var perno = new GameObject("perno").transform;
                perno.SetParent(radice.transform, false);
                perno.localRotation = Quaternion.Euler(5f, 10f, 15f);
                var osso = new GameObject("osso").transform;
                osso.SetParent(radice.transform, false);
                osso.localRotation = Quaternion.Euler(-15f, 5f, 25f);
                var guida = radice.AddComponent<OssaDaPerni>();
                guida.Imposta(new OssaDaPerni.Coppia[0]);
                guida.Aggiungi(perno, osso);
                var riposo = osso.rotation;
                perno.localRotation = perno.localRotation * Quaternion.Euler(0f, 0f, 30f);
                typeof(OssaDaPerni).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(guida, null);
                var atteso = perno.rotation * Quaternion.Inverse(Quaternion.Euler(5f, 10f, 15f)) * riposo;
                Assert.That(Quaternion.Angle(atteso, osso.rotation), Is.LessThan(Tolleranza));
            }
            finally
            {
                Object.DestroyImmediate(radice);
            }
        }
    }
}
