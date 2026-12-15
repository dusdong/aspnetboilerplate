using System.Collections.Generic;
using System.Threading.Tasks;
using Abp.Data.SelectList;

namespace Abp.Authorization.User;

public interface IAbpUserService
{
    Task<string> GetUserNameByIdAsync(long userId);

    string GetUserNameById(long userId);

    Task<string> GetNameByIdAsync(long userId);

    string GetNameById(long userId);

    Task<string> GetUserNameByIdAsync(long? userId);

    string GetUserNameById(long? userId);

    Task<string> GetNameByIdAsync(long? userId);

    string GetNameById(long? userId);

    IReadOnlyDictionary<long, string> GetNamesByIds(IReadOnlyCollection<long> userIds);

    Task<long?> GetUserIdByNameAsync(string userName);

    long? GetUserIdByName(string userName);

    List<UserIdentifier> GetAllUserIdentifier();

    List<SelectListItem<long>> GetSelectListItems();

    List<SelectListItem<string>> GetNameOptions();

    Task<UserIdentifier> ToUserIdentifierAsync(long userId);

    UserIdentifier ToUserIdentifier(long userId);

    Task<bool> IsAdminAsync(long userId);

    bool IsAdmin(long userId);
}
