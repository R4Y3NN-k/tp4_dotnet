using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace AspCoreFirstApp.Models
{
    
    public class MovieReview
    {
       
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

       
        public int MovieId { get; set; }

        public string Author { get; set; } = string.Empty;

        public int Rating { get; set; }

        public string? Comment { get; set; }

        
        public List<string> Tags { get; set; } = new();

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

       
        [BsonExtraElements]
        public BsonDocument? Extra { get; set; }
    }
}
