namespace Recomendations;

using Response;
using User;

public class RecomendationsService{
    private readonly RecomendationsRepository _repository;
    private readonly UserRepository _userservice;

    public RecomendationsService(RecomendationsRepository repository, UserRepository userservice)
    {
        this._repository =repository;
        this._userservice = userservice;
    }
      public async Task<Result<IReadOnlyList<RecomendationsDTO>>> booksThatMyFriendsAreLookingtopN(string userId,int N){
          if(string.IsNullOrWhiteSpace(userId)){
              return Result<IReadOnlyList<RecomendationsDTO>>.Failiure(new Error("USER_ID_REQUIRED","User id is required.",ErrorType.Validation));
          }
          if(N<1){
              return Result<IReadOnlyList<RecomendationsDTO>>.Failiure(new Error("INVALID_TOP_N","Number of recommendations must be at least 1.",ErrorType.Validation));
          }
          //first we check userId
          var foundUser=await _userservice.GetUserHash(userId);
          if(foundUser==null){
              return Result<IReadOnlyList<RecomendationsDTO>>.Failiure(new Error("USER_NOT_FOUND","User was not found.",ErrorType.NotFound));
          }
          var recommendations=await _repository.booksThatMyFriendsAreLookingtopN(userId,N);
          return Result<IReadOnlyList<RecomendationsDTO>>.Succes(recommendations);
      }
}
