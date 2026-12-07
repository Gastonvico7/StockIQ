namespace StockIQ.Application
{
    // Las fechas se guardan en UTC. Esta clase calcula el "hoy" y las horas
    // en hora argentina (UTC-3 todo el año, no usa horario de verano).
    public static class HoraLocal
    {
        private static readonly TimeSpan Desfase = TimeSpan.FromHours(-3);

        // Fecha y hora actuales en Argentina
        public static DateTime Ahora =>
            DateTime.SpecifyKind(DateTime.UtcNow + Desfase, DateTimeKind.Unspecified);

        // Día de hoy en Argentina (a las 00:00)
        public static DateTime Hoy => Ahora.Date;

        // De hora argentina a UTC (para consultar la base)
        public static DateTime AUtc(DateTime local) =>
            DateTime.SpecifyKind(local - Desfase, DateTimeKind.Utc);

        // De UTC a hora argentina (para mostrar)
        public static DateTime ALocal(DateTime utc) =>
            DateTime.SpecifyKind(utc + Desfase, DateTimeKind.Unspecified);
    }
}