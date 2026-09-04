using ModelScript.Infrastructure.Helpers;
using ModelScript.Models.Results;
using ModelScript.Scripting.Models;

namespace ModelScript.Application.Services
{
    public static class ScriptSaveService
    {
        public static ScriptValidationResult Save(ScriptInfo script)
        {
            ScriptModelContextService.Normalize(script);
            ScriptValidationResult result = ScriptValidator.ValidateForSave(script);
            if (!result.Success)
                return result;

            ScriptHelper.SaveToJson(script);
            return result;
        }
    }
}
