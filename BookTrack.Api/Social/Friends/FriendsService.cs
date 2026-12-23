namespace Friends;
using  User;
using Response;
public class FriendsService{
    private readonly FriendsRepository _repository;
    private readonly UserRepository _userRepo;
    public FriendsService(FriendsRepository repo,UserRepository userRepo){
        _repository=repo;
        _userRepo=userRepo;
    }
    private async Task<bool>CheckIds(string userId,string friendUserId){
        if(await _userRepo.GetUserHash(userId)==null){
            return false;
        }
        if(await _userRepo.GetUserHash(friendUserId)==null){
            return false;
        }
        return true;
    }
    public async Task<bool>SendAFriendRequestAsync(string userId,string friendUserId){

        if(string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(friendUserId)){
            return false;
        }
        if(!(await CheckIds(userId,friendUserId))){
            return false;
        }

        return await _repository.SendAFriendRequestAsync(userId,friendUserId);

    }

    public async Task<bool>RefuseFriendRequestAsync(string userId,string friendUserId){

        if(string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(friendUserId)){
            return false;
        }

        if(!(await CheckIds(userId,friendUserId))){
            return false;
        }

        return await _repository.RefuseFriendRequestAsync(userId,friendUserId);

    }

    public async Task<bool>AcceptFriendRequestAsync(string userId,string friendUserId){

        if(string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(friendUserId)){
            return false;
        }

        if(!(await CheckIds(userId,friendUserId))){
            return false;
        }

        return await _repository.AcceptFriendRequestAsync(userId,friendUserId);

    }

    public async Task<bool>UnfolowAFriendAsync(string userId,string friendUserId){

        if(string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(friendUserId)){
            return false;
        }

        if(!(await CheckIds(userId,friendUserId))){
            return false;
        }

        return await _repository.UnfolowAFriend(userId,friendUserId);

    }
}
