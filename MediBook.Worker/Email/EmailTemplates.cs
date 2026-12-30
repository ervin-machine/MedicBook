using System.Globalization;
using System.Net;
using MedicBook.Contracts.Messaging;

namespace MediBook.Worker.Email;

/// <summary>Tekst emailova. Svaki korisnicki unos prolazi kroz HtmlEncode.</summary>
public static class EmailTemplates
{
    public static EmailContent AppointmentCreated(AppointmentCreatedMessage m) => Build(m.Appointment,
        "Termin zakazan",
        $"""
         <p>Vaš zahtjev za termin je zaprimljen i čeka potvrdu ordinacije.</p>
         {Details(m.Appointment)}
         <p>Javićemo vam čim doktor potvrdi termin.</p>
         """);

    public static EmailContent AppointmentRejected(AppointmentRejectedMessage m) => Build(m.Appointment,
        "Termin odbijen",
        $"""
         <p>Nažalost, vaš termin je odbijen ili otkazan.</p>
         {Details(m.Appointment)}
         <p><b>Razlog:</b> {E(m.Reason)}</p>
         <p>Možete zakazati novi termin u aplikaciji MediBook.</p>
         """);

    public static EmailContent AppointmentReminder(AppointmentReminderMessage m) => Build(m.Appointment,
        "Podsjetnik: termin sutra",
        $"""
         <p>Podsjećamo vas na termin u narednih 24 sata.</p>
         {Details(m.Appointment)}
         <p>Ako ne možete doći, javite se ordinaciji na vrijeme.</p>
         """);

    public static EmailContent RefundProcessed(RefundProcessedMessage m) => Build(m.Appointment,
        "Novac je vraćen",
        $"""
         <p>Za otkazan termin izvršen je povrat novca.</p>
         {Details(m.Appointment)}
         <p><b>Iznos:</b> {FormatMoney(m.Amount, m.Currency)}<br/>
            <b>Datum povrata:</b> {DateTime.Now.ToString("dd.MM.yyyy.", CultureInfo.InvariantCulture)}</p>
         <p>Novac će biti vidljiv na vašem računu za nekoliko radnih dana.</p>
         """);

    private static EmailContent Build(AppointmentInfo a, string title, string body) => new(
        a.PatientEmail,
        a.PatientName,
        $"MediBook: {title}",
        $"""
         <div style="font-family:Arial,sans-serif;max-width:560px">
           <h2 style="color:#2563EB">{E(title)}</h2>
           <p>Poštovani/a {E(a.PatientName)},</p>
           {body}
           <p style="color:#6B7280;font-size:12px">Ovo je automatska poruka, molimo ne odgovarajte na nju.</p>
         </div>
         """);

    private static string Details(AppointmentInfo a) =>
        $"""
         <p><b>Doktor:</b> dr. {E(a.DoctorName)} ({E(a.SpecializationName)})<br/>
            <b>Termin:</b> {a.StartTime.ToString("dd.MM.yyyy. 'u' HH:mm", CultureInfo.InvariantCulture)}<br/>
            <b>Lokacija:</b> {E(a.OfficeAddress ?? a.CityName)}</p>
         """;

    private static string FormatMoney(decimal amount, string currency) =>
        $"{amount.ToString("0.00", CultureInfo.InvariantCulture)} {(currency.Equals("bam", StringComparison.OrdinalIgnoreCase) ? "KM" : currency.ToUpperInvariant())}";

    /// <summary>HTML escape: razlog odbijanja je napisao covjek i moze sadrzavati &lt;, &gt;, &amp;...</summary>
    private static string E(string text) => WebUtility.HtmlEncode(text);
}