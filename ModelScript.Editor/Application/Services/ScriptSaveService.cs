using ModelScript.Infrastructure.Helpers;
using ModelScript.Models.Results;
using ModelScript.Scripting.Models;

namespace ModelScript.Application.Services
{
    public sealed class ScriptSaveService
    {
        private readonly ScriptValidator _validator;

        public ScriptSaveService(ScriptValidator validator)
        {
            _validator = validator;
        }

        public ScriptValidationResult Save(ScriptInfo script)
        {
            ScriptModelContextService.Normalize(script);
            ScriptValidationResult result = _validator.ValidateForSave(script);
            if (!result.Success)
                return result;

            ScriptHelper.SaveToJson(script);
            return result;
        }
    }
}
