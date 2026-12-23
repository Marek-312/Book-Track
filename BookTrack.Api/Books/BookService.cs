namespace Books;

using User;

public class BookService
{
    private readonly BookRepository repository;
    private readonly UserRepository userservice;
    public async Task<bool> SaveBookAsync(BookCreateDTO book)
    {
        //the book is the same if isbn and author and title are the same any other casethey are diferent
        var bookIds=await repository.CheckWhetherBookExists(book);
        if(bookIds.Any()){
            return false;
        }
        Guid g = Guid.NewGuid();
        //from this point on we are sure that the book does not exist
        var bookWhole=new Book{
            id = g.ToString(),
            title = book.title,
            author =book.author,
            isbn = book.isbn,
            publishedYear = book.publishedYear,
            coverUrl = book.coverUrl,
            edition = book.edition,
            editionNum = book.editionNum,
            rating = -1,
            amountOfRatings = 0,
            ratingSum = 0,
        };
        bool savedBook=await repository.SaveBookAsync(bookWhole);
        return savedBook;
    }

    public async Task<Book[]>FindBooksByAuhtor(string author){

        var bookIds= await repository.FindBooksIdByAuthorAsync(author);
        var books = await Task.WhenAll(bookIds.Select(x => repository.FindBookById(x)));
        return books;

    }
    public async Task<Book[]>FindBooksByTitle(string title){

        var bookIds= await repository.FindBooksIdByTitleAsync(title);
        var books = await Task.WhenAll(bookIds.Select(x => repository.FindBookById(x)));
        return books;

    }
    public async Task<Book[]>FindBooksByNameAndAuthor(string author,string title){
        var bookIds=await repository.CheckWhetherBookExistsByNameAndAuthor(author,title);
        var books = await Task.WhenAll(bookIds.Select(x => repository.FindBookById(x)));
        return books;
    }

    //function to rate a book
    public async Task<bool> AddRating(string userId,string bookId,double newRating){
        var foundBook=await repository.FindBookById(bookId);//redundant check but better be safe
        if(foundBook==null){
            return false;
        }
        var foundUser=await userservice.GetUserHash(userId);
        if(foundUser==null){
            return false;
        }
        //checking whether the book has been read
        var result2=await repository.HasUserReadThisBook(userId,bookId);
        if(result2==false){
            return false;
        }
        return await repository.AddRating(bookId,newRating);

    }

    public async Task<bool> StartReadingABook(string userId, string bookId)
    {
        if (!await UserAndBookExist(userId, bookId))
        {
            return false;
        }
        await repository.StartReadingABook(userId, bookId);
        return true;
    }

    public async Task<bool> WantsToRead(string userId, string bookId)
    {
        if (!await UserAndBookExist(userId, bookId))
        {
            return false;
        }
        await repository.WantsToRead(userId, bookId);
        return true;
    }

    public async Task<bool> HasReadABook(string userId, string bookId, double? newRating = null, string rateText = null)
    {
        if (newRating.HasValue && (newRating < 1 || newRating > 5))
        {
            return false;
        }
        if (!await UserAndBookExist(userId, bookId))
        {
            return false;
        }
        return await repository.HasReadABook(userId, bookId, newRating, rateText);
    }

    private async Task<bool> UserAndBookExist(string userId, string bookId)
    {
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(bookId))
        {
            return false;
        }
        var foundUser = await userservice.GetUserHash(userId);
        if (foundUser == null)
        {
            return false;
        }
        var foundBook = await repository.FindBookById(bookId);
        return foundBook != null;
    }

}
