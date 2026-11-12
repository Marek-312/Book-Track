namespace Books;

public record Book
{
    public required int id;
    public required string title;
    public string? author;
    public string? isbn;
    public int? publishedYear;
    public string? coverUrl;
    public required double rating;

}