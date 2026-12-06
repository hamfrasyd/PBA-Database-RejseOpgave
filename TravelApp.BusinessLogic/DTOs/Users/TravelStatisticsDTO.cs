namespace TravelApp.BusinessLogic.DTOs.Users
{
    public class TravelStatisticsDTO
    {
        public int CompletedTrips { get; set; }
        public int VisitedCities { get; set; }
        public int VisitedCountries { get; set; }
        public int VisitedContinents { get; set; }
        public int TravelDays { get; set; }
    }
}
