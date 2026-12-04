namespace Whisk_Bliss.Models;

public class StaffAttendance
{
    public int Id { get; set; }

    // Foreign key to Staff.Id (the integer database key).
    public int StaffRecordId { get; set; }

    // Values in these properties and columns are India local time (IST).
    public DateTime LoginTimeIndia { get; set; }
    public DateTime? LogoutTimeIndia { get; set; }

    public Staff Staff { get; set; } = null!;
}
