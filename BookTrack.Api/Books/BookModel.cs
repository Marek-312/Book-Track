namespace Books;

public record Book
{
    public required string id;
    public required string title;
    public required string author;
    public required string isbn;
    public required string edition;
    public int? editionNum = 0;
    public int? publishedYear;
    public string? coverUrl;

    public double? rating = 0.0;
    public long? amountOfRatings = 0;
    public double? ratingSum = 0.0;

}
public record BookCreateDTO
{

    public required string title;
    public required string author;
    public required string isbn;
    public required string edition;
    public int? editionNum;
    public int? publishedYear;
    public string? coverUrl;

}

public class MyBookDTO
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public string Isbn { get; set; } = string.Empty;
    public string Edition { get; set; } = string.Empty;
    public int? EditionNum { get; set; }
    public int? PublishedYear { get; set; }
    public string? CoverUrl { get; set; }
    public double? Rating { get; set; }
    public long? AmountOfRatings { get; set; }
    public double? RatingSum { get; set; }
    public string Status { get; set; } = string.Empty;
    public double? MyRating { get; set; }
    public string? MyReview { get; set; }
}

public class UserBookState
{
    public string BookId { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public double? MyRating { get; set; }
    public string? MyReview { get; set; }
}
