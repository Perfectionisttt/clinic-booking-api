namespace ClinicBooking.Domain.Enums;

public enum UserRole
{
    Admin = 1,
    Doctor = 2,
    Patient = 3
}

public enum AppointmentStatus
{
    Pending = 1,
    Confirmed = 2,
    Completed = 3,
    Cancelled = 4,
    NoShow = 5
}
