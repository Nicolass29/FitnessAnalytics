using FitnessAnalytics.Server.Data;
using FitnessAnalytics.Server.Models;
using FitnessAnalytics.Server.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace FitnessAnalytics.Server.Middleware;

public sealed class RequireCompleteProfileAttribute : TypeFilterAttribute
{
    public RequireCompleteProfileAttribute() : base(typeof(CompleteProfileFilter)) { }

    private sealed class CompleteProfileFilter(ApiContext db, ICurrentUserService currentUser) : IAsyncResourceFilter
    {
        public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
        {
            var ct = context.HttpContext.RequestAborted;
            var userId = await currentUser.GetUserIdAsync(ct);
            var profile = await db.Users.Where(user => user.Id == userId)
                .Select(user => new { user.BirthDate, user.Sex, user.HeightM })
                .SingleOrDefaultAsync(ct);
            if (profile is not null &&
                User.HasRequiredProfile(profile.BirthDate, profile.Sex, profile.HeightM, DateOnly.FromDateTime(DateTime.Today)))
            {
                await next();
                return;
            }

            context.Result = new ConflictObjectResult(new
            {
                message = "Preencha a data de nascimento, o sexo e a altura em Meu perfil para importar planilhas.",
                code = "profile_incomplete"
            });
        }
    }
}
