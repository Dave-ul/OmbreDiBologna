namespace OmbreDiBologna
{
    /// <summary>Punto in gradi WGS84, come in OpenStreetMap.</summary>
    public readonly struct PuntoGeo
    {
        public readonly double Lat;
        public readonly double Lon;

        public PuntoGeo(double lat, double lon)
        {
            Lat = lat;
            Lon = lon;
        }

        public override string ToString() => $"{Lat:0.0000000} {Lon:0.0000000}";
    }
}
