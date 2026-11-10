using StackExchange.Redis;

public class BookRepository{
    private static readonly ConnectionMultiplexer repository;
    BookRepository(){
        repository=ConnectionMultiplexer.Connect("localhost:6379,password=secret_password");

    }
}