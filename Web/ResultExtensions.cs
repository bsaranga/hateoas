using Hateoas.Domain;

namespace Hateoas.Web;

public static class ResultExtensions
{
    /// <summary>
    /// Domain errors as "field name -> message" for a form view. The domain names fields
    /// after its own properties, and form models use the same names, so the messages land
    /// beside the right inputs. Errors with no field are gathered under "".
    /// </summary>
    public static Dictionary<string, string> FieldErrors(this Result result)
    {
        var errors = new Dictionary<string, string>();
        foreach (var error in result.Errors)
        {
            errors.TryAdd(error.Field ?? "", error.Message); // first message per field wins
        }
        return errors;
    }
}
