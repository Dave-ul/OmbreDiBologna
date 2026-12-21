using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Porta vertici e normali di una mesh di prefab nello spazio della radice applicando la matrice del suo nodo:
    /// i prefab Quaternius sono FBX con asse Z in alto, ruotati di 90 gradi e in centimetri sul nodo.
    /// </summary>
    public static class GeometriaPrefabArredo
    {
        public static (Vector3[] Vertici, Vector3[] Normali) Trasforma(Mesh mesh, Matrix4x4 matrice)
        {
            if (mesh == null) return (System.Array.Empty<Vector3>(), System.Array.Empty<Vector3>());
            var sorgenti = mesh.vertices;
            var normaliSorgenti = mesh.normals;
            var vertici = new Vector3[sorgenti.Length];
            var normali = new Vector3[sorgenti.Length];
            var matriceNormali = matrice.inverse.transpose;
            for (var i = 0; i < sorgenti.Length; i++)
            {
                vertici[i] = matrice.MultiplyPoint3x4(sorgenti[i]);
                var normale = i < normaliSorgenti.Length
                    ? matriceNormali.MultiplyVector(normaliSorgenti[i])
                    : Vector3.up;
                normali[i] = normale.sqrMagnitude > 1e-12f ? normale.normalized : Vector3.up;
            }
            return (vertici, normali);
        }

        /// <summary>Matrice del MeshFilter rispetto alla radice del prefab, con la radice tenuta come origine.</summary>
        public static Matrix4x4 MatriceFiltro(Transform radice, Transform filtro) => filtro.localToWorldMatrix;
    }
}
