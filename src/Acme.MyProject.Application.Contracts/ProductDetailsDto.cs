using System;
using System.Collections.Generic;
using System.Text;

using System.Collections.Generic;

namespace Acme.MyProject
{
    public class ProductDetailsDto
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public string? Description { get; set; }
        public int Price { get; set; }
        public int CurrentStock { get; set; }
        public string? BrandName { get; set; }
        public List<string> CategoryNames { get; set; } = new();
        public int RatingCount { get; set; }
        public double AverageRating { get; set; }
        public int? RatingQuestionId { get; set; }   // null = this product has no Rating question
        public int? MyRating { get; set; }           // null = current user hasn't rated yet
        public List<FeedbackDto> Feedbacks { get; set; } = new();
        public bool HasPicture { get; set; }
        public List<int> ImageIds { get; set; } = new();
        public List<QuestionDetailsDto> Questions { get; set; } = new();
    }

    public class QuestionDetailsDto
    {
        public string QuestionText { get; set; } = "";
        public List<string> Answers { get; set; } = new();
    }
}
