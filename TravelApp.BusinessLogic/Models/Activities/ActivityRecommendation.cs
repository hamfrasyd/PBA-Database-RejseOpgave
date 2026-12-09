using TravelApp.BusinessLogic.Models.Locations;
using TravelApp.BusinessLogic.Models.Users;

namespace TravelApp.BusinessLogic.Models.Activities
{
    /// <summary>Represents a saved AI-generated activity recommendation.</summary>
    public class ActivityRecommendation
    {
        // Fields
        private int _id;
        private string _reason;
        private int _ageAtGeneration;
        private DateTime _createdAtUtc;
        private string _modelName;
        private string _promptVersion;
        private TravelUser? _user;
        private City? _city;
        private Activity? _activity;

        // Properties
        /// <summary>Gets or sets the identifier.</summary>
        public int Id
        {
            get { return _id; }
            set { _id = value; }
        }

        /// <summary>Gets or sets the AI-generated explanation.</summary>
        public string Reason
        {
            get { return _reason; }
            set { _reason = value; }
        }

        /// <summary>Gets or sets the user's age when the recommendation was generated.</summary>
        public int AgeAtGeneration
        {
            get { return _ageAtGeneration; }
            set { _ageAtGeneration = value; }
        }

        /// <summary>Gets or sets the generation time in UTC.</summary>
        public DateTime CreatedAtUtc
        {
            get { return _createdAtUtc; }
            set { _createdAtUtc = value; }
        }

        /// <summary>Gets or sets the name of the AI model used.</summary>
        public string ModelName
        {
            get { return _modelName; }
            set { _modelName = value; }
        }

        /// <summary>Gets or sets the version of the prompt used.</summary>
        public string PromptVersion
        {
            get { return _promptVersion; }
            set { _promptVersion = value; }
        }

        /// <summary>Gets or sets the user receiving the recommendation.</summary>
        public TravelUser? User
        {
            get { return _user; }
            set { _user = value; }
        }

        /// <summary>Gets or sets the requested city.</summary>
        public City? City
        {
            get { return _city; }
            set { _city = value; }
        }

        /// <summary>Gets or sets the recommended activity.</summary>
        public Activity? Activity
        {
            get { return _activity; }
            set { _activity = value; }
        }

        /// <summary>Initializes a new ActivityRecommendation instance.</summary>
        public ActivityRecommendation()
        {
            _reason = string.Empty;
            _modelName = string.Empty;
            _promptVersion = string.Empty;
        }
    }
}