using System;

namespace ClinicAppointmentSystem
{
    public sealed class Doctor
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Department { get; set; }
        public string ClinicTime { get; set; }
        public string Location { get; set; }

        public string DisplayName
        {
            get
            {
                if (Id == "ALL")
                {
                    return string.Format("{0} (顯示{1}所有門診)", Name, Department);
                }
                return string.Format("{0} - {1} ({2}, {3}, {4})", Id, Name, Department, ClinicTime, Location);
            }
        }
    }

    public sealed class Appointment
    {
        public DateTime Date { get; set; }
        public string DoctorId { get; set; }
        public int Number { get; set; }
        public string PatientName { get; set; }
        public string Status { get; set; }

        public string DateText
        {
            get { return Date.ToString("yyyy-MM-dd"); }
        }

        public string MaskedPatientName
        {
            get { return MaskName(PatientName); }
        }

        private static string MaskName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return string.Empty;
            }

            name = name.Trim();
            if (name.Length == 1)
            {
                return name;
            }

            if (name.Length == 2)
            {
                return name.Substring(0, 1) + "O";
            }

            return name.Substring(0, 1) + "O" + name.Substring(name.Length - 1, 1);
        }
    }
}
