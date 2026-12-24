namespace Books;

using Response;
using User;

public class BookService
{
    private readonly BookRepository repository;
    private readonly UserRepository userservice;

    public BookService(BookRepository repository, UserRepository userservice)
    {
        this.repository = repository;
        this.userservice = userservice;
    }

    public async Task<Result<bool>> SaveBookAsync(BookCreateDTO book)
    {
        if (book == null ||
            string.IsNullOrWhiteSpace(book.title) ||
            string.IsNullOrWhiteSpace(book.author) ||
            string.IsNullOrWhiteSpace(book.isbn) ||
            string.IsNullOrWhiteSpace(book.edition))
        {
            return Result<bool>.Failiure(new Error("BOOK_FIELDS_REQUIRED","Title, author, isbn and edition are required.",ErrorType.Validation));
        }
        //the book is the same if isbn and author and title are the same any other casethey are diferent
        var bookIds=await repository.CheckWhetherBookExists(book);
        if(bookIds.Any()){
            return Result<bool>.Failiure(new Error("BOOK_ALREADY_EXISTS","A book with the same title, author and edition already exists.",ErrorType.Conflict));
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
        if(!savedBook){
            return Result<bool>.Failiure(new Error("BOOK_SAVE_FAILED","Could not save the book.",ErrorType.Conflict));
        }
        return Result<bool>.Succes(true);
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

    public async Task<Result<Dictionary<string,string>>> FindTopNRatings(long N)
    {
        if (N < 1)
        {
            return Result<Dictionary<string,string>>.Failiure(new Error("INVALID_TOP_N","Number of top ratings must be at least 1.",ErrorType.Validation));
        }
        var ratings = await repository.FindTopNRatings(N);
        return Result<Dictionary<string,string>>.Succes(ratings);
    }

    //function to rate a book
    public async Task<Result<bool>> AddRating(string userId,string bookId,double newRating){
        var ratingError = ValidateRating(newRating);
        if (ratingError != null)
        {
            return Result<bool>.Failiure(ratingError);
        }
        var validationError = await ValidateUserAndBook(userId, bookId);
        if (validationError != null)
        {
            return Result<bool>.Failiure(validationError);
        }
        //checking whether the book has been read
        var hasRead = await repository.HasUserReadThisBook(userId, bookId);
        if (!hasRead)
        {
            return Result<bool>.Failiure(new Error("BOOK_NOT_READ","You can only rate a book you have read.",ErrorType.Conflict));
        }
        var success = await repository.UpsertRatingAsync(userId, bookId, newRating);
        if (!success)
        {
            return Result<bool>.Failiure(new Error("RATING_SAVE_FAILED","Could not save the rating.",ErrorType.Conflict));
        }
        return Result<bool>.Succes(true);
    }

    public async Task<Result<IReadOnlyList<Book>>> GetBooksAsync(string? query)
    {
        var books = await repository.GetAllBooksAsync();
        var search = query?.Trim();
        if (!string.IsNullOrWhiteSpace(search))
        {
            books = books
                .Where(book =>
                    book.title.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    book.author.Contains(search, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }
        return Result<IReadOnlyList<Book>>.Succes(books);
    }

    public async Task<Result<Book>> GetBookByIdAsync(string bookId)
    {
        if (string.IsNullOrWhiteSpace(bookId))
        {
            return Result<Book>.Failiure(new Error("BOOK_ID_REQUIRED", "Book id is required.", ErrorType.Validation));
        }
        var book = await repository.FindBookById(bookId);
        if (book == null)
        {
            return Result<Book>.Failiure(new Error("BOOK_NOT_FOUND", "Book was not found.", ErrorType.NotFound));
        }
        return Result<Book>.Succes(book);
    }

    public async Task<Result<IReadOnlyList<MyBookDTO>>> GetMyBooksAsync(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Result<IReadOnlyList<MyBookDTO>>.Failiure(new Error("USER_ID_REQUIRED", "User id is required.", ErrorType.Validation));
        }
        var foundUser = await userservice.GetUserHash(userId);
        if (foundUser == null)
        {
            return Result<IReadOnlyList<MyBookDTO>>.Failiure(new Error("USER_NOT_FOUND", "User was not found.", ErrorType.NotFound));
        }

        var states = await repository.GetUserBookStatesAsync(userId);
        var myBooks = await Task.WhenAll(states.Select(async state =>
        {
            var book = await repository.FindBookById(state.BookId);
            if (book == null)
            {
                return null;
            }
            return new MyBookDTO
            {
                Id = book.id,
                Title = book.title,
                Author = book.author,
                Isbn = book.isbn,
                Edition = book.edition,
                EditionNum = book.editionNum,
                PublishedYear = book.publishedYear,
                CoverUrl = book.coverUrl,
                Rating = book.rating,
                AmountOfRatings = book.amountOfRatings,
                RatingSum = book.ratingSum,
                Status = state.Status,
                MyRating = state.MyRating,
                MyReview = state.MyReview
            };
        }));

        return Result<IReadOnlyList<MyBookDTO>>.Succes(myBooks.Where(book => book != null).Select(book => book!).ToList());
    }

    public async Task<Result<bool>> StartReadingABook(string userId, string bookId)
    {
        var validationError = await ValidateUserAndBook(userId, bookId);
        if (validationError != null)
        {
            return Result<bool>.Failiure(validationError);
        }
        await repository.StartReadingABook(userId, bookId);
        return Result<bool>.Succes(true);
    }

    public async Task<Result<bool>> WantsToRead(string userId, string bookId)
    {
        var validationError = await ValidateUserAndBook(userId, bookId);
        if (validationError != null)
        {
            return Result<bool>.Failiure(validationError);
        }
        await repository.WantsToRead(userId, bookId);
        return Result<bool>.Succes(true);
    }

    public async Task<Result<bool>> HasReadABook(string userId, string bookId, double? newRating = null, string rateText = null)
    {
        var ratingError = ValidateRating(newRating);
        if (ratingError != null)
        {
            return Result<bool>.Failiure(ratingError);
        }
        var validationError = await ValidateUserAndBook(userId, bookId);
        if (validationError != null)
        {
            return Result<bool>.Failiure(validationError);
        }
        var success = await repository.HasReadABook(userId, bookId, newRating, rateText);
        if (!success)
        {
            return Result<bool>.Failiure(new Error("BOOK_READ_FAILED","Could not mark the book as read.",ErrorType.Conflict));
        }
        return Result<bool>.Succes(true);
    }

    private static Error? ValidateRating(double? rating)
    {
        if (rating.HasValue && !(rating.Value >= 1 && rating.Value <= 5))
        {
            return new Error("INVALID_RATING","Rating must be between 1 and 5.",ErrorType.Validation);
        }
        return null;
    }

    private async Task<Error?> ValidateUserAndBook(string userId, string bookId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return new Error("USER_ID_REQUIRED","User id is required.",ErrorType.Validation);
        }
        if (string.IsNullOrWhiteSpace(bookId))
        {
            return new Error("BOOK_ID_REQUIRED","Book id is required.",ErrorType.Validation);
        }
        var foundBook = await repository.FindBookById(bookId);
        if (foundBook == null)
        {
            return new Error("BOOK_NOT_FOUND","Book was not found.",ErrorType.NotFound);
        }
        var foundUser = await userservice.GetUserHash(userId);
        if (foundUser == null)
        {
            return new Error("USER_NOT_FOUND","User was not found.",ErrorType.NotFound);
        }
        return null;
    }

}
