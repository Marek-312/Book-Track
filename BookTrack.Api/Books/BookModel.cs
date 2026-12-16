namespace Books;

public record Book
{
    public required string id;
    public required string title;
    public required string author;
    public required string isbn;
    public required string edition;
    public required int editionNum=0;
    public int? publishedYear;
    public string? coverUrl;

    public  double? rating=0.0;
    public  long? amountOfRatings=0;
    public  double? ratingSum=0.0;

}
public record BookCreateDTO{

    public required string title;
    public required string author;
    public required string isbn;
    public required string edition;
    public required int editionNum;
    public int? publishedYear;
    public string? coverUrl;

}
