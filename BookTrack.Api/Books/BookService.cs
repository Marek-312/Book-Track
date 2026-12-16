namespace Books;

using User;

public class BookService
{
    private readonly BookRepository repository;
    private readonly UserRepository userservice;
    public async Task<bool>SaveBookAsync(string userId,BookCreateDTO book){
        //the book title and the book author must be unique, so no 2 authors can create the same named book
        var foundBook=await repository.FindBookIdByTitleAsync(book.title);

        if(foundBook!=null){
            return false;
        }

        var foundAuthor=await repository.FindBookIdByAuthorAsync(book.author);

        if(foundAuthor!=null){
            var foundBookByAuhtor=await repository.FindBookById(foundAuthor);

            if(foundBookByAuhtor.author.Equals(book.author)){

                return false;

            }

        }
        //now we know that surely there is no such book and its creation is valid
        Guid g = Guid.NewGuid();

        var  b1 =new Book{

            id=g.ToString(),

            title=book.title,

            author=book.author,

            isbn=book.isbn,

            publishedYear=book.publishedYear,

            coverUrl=null

        };

        return await repository.SaveBookAsync(b1);

    }
}
