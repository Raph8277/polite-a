using System.Globalization;

namespace Politikus.Web.Components.Shared;

/// <summary>Affichage des dates à l'heure de Paris, quel que soit le fuseau du serveur.</summary>
public static class ParisTime
{
    public static readonly TimeZoneInfo Zone =TimeZoneInfo.FindSystemTimeZoneById("Europe/Paris");
    private static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");

    public static DateTime ToParis(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zone);

    public static DateTime Now => ToParis(DateTime.UtcNow);

    public static string DayLabel(DateTime parisDate)
    {
        var today = Now.Date;
        if (parisDate == today) return "Aujourd'hui";
        if (parisDate == today.AddDays(-1)) return "Hier";
        return parisDate.ToString("dddd d MMMM", Fr);
    }

    /// <summary>« à l'instant », « il y a 12 min », « il y a 3 h »…</summary>
    public static string Ago(DateTime utc)
    {
        var d = DateTime.UtcNow - utc;
        if (d < TimeSpan.FromMinutes(1)) return "à l'instant";
        if (d < TimeSpan.FromHours(1)) return $"il y a {(int)d.TotalMinutes} min";
        if (d < TimeSpan.FromDays(1)) return $"il y a {(int)d.TotalHours} h";
        return $"le {ToParis(utc).ToString("dd/MM à HH:mm", Fr)}";
    }
}
