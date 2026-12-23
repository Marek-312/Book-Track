namespace Recomendations;

using User;

public class RecomendationsService{
    private readonly RecomendationsRepository _repository;
    private readonly UserRepository _userservice;

    public RecomendationsService(RecomendationsRepository repository, UserRepository userservice)
    {
        this._repository =repository;
        this._userservice = userservice;
    }
}
