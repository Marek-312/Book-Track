namespace Books;

public record Book
{
    public required string id;
    public required string title;
    public required string author;
    public string? isbn;
    public int? publishedYear;
    public string? coverUrl;
    public required double rating=0.0;
    public required long amountOfRatings=0;
    public required double ratingSum=0.0;

}
public record BookCreateDTO{

    public required string title;
    public required string author;
    public string? isbn;
    public int? publishedYear;
    public string? coverUrl;

}
