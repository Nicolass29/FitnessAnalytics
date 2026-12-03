
using FitnessAnalytics.Server.Data;
using FitnessAnalytics.Server.Dtos.Diet;
using FitnessAnalytics.Server.Dtos.DietImport;
using FitnessAnalytics.Server.Exceptions;
using FitnessAnalytics.Server.Models;
using FitnessAnalytics.Server.Services;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace FitnessAnalytics.Server.Service;

public class DietService : IDietService
{
    private readonly ApiContext _db;
    private readonly ICurrentUserService _currentUser;

    public DietService(
        ApiContext db,
        ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<DietResponse> GetCurrentAsync(CancellationToken ct)
    {
        var userId = await _currentUser.GetUserIdAsync(ct);

        var diet = await _db.Diets
            .AsNoTracking()
            .Include(d => d.Meals.OrderBy(m => m.SortOrder))
                .ThenInclude(m => m.Foods.OrderBy(f => f.SortOrder))
            .FirstOrDefaultAsync(
                d => d.UserId == userId && d.IsActive,
                ct)
            ?? throw new NotFoundException(
                "Nenhuma dieta ativa encontrada.");

        var today = DateOnly.FromDateTime(DateTime.Today);

        var mealIds = diet.Meals
            .Select(m => m.Id)
            .ToList();

        var completedMealIds = await _db.MealLogs
            .AsNoTracking()
            .Where(l => mealIds.Contains(l.MealId) && l.Date == today)
            .Select(l => l.MealId)
            .ToListAsync(ct);

        return ToResponse(diet, completedMealIds.ToHashSet());
    }

    // Importa uma dieta a partir dos dados validados do Excel.
    public async Task<DietResponse> ImportAsync(
        DietImportPreviewResponse preview,
        CancellationToken ct)
    {
        if (!preview.IsValid || preview.Errors.Count > 0)
        {
            throw new ArgumentException(
                "Não é possível importar uma dieta com erros na planilha.");
        }

        if (preview.Meals.Count == 0)
        {
            throw new ArgumentException(
                "A dieta precisa possuir pelo menos uma refeição.");
        }

        var userId = await _currentUser.GetUserIdAsync(ct);

        // Inicia uma transação para garantir que todas as operações
        // sejam concluídas juntas ou desfeitas em caso de falha.
        await using var transaction =
            await _db.Database.BeginTransactionAsync(ct);

        try
        {
            // Arquiva a dieta ativa anterior, se existir.
            var currentDiet = await _db.Diets
                .FirstOrDefaultAsync(
                    d => d.UserId == userId && d.IsActive,
                    ct);

            if (currentDiet != null)
            {
                currentDiet.IsActive = false;
                currentDiet.ArchivedAt = DateTime.UtcNow;
            }

            // Cria a nova dieta.
            var newDiet = new Diet
            {
                UserId = userId,
                Goal = preview.Goal.Trim(),
                DailyCalories = preview.DailyCalories,
                ProteinGoalG = preview.ProteinGoalG ?? 0,
                IsActive = true,
                ArchivedAt = null
            };

            // Cria as refeições e seus alimentos.
            for (var mealIndex = 0;
                 mealIndex < preview.Meals.Count;
                 mealIndex++)
            {
                var mealPreview = preview.Meals[mealIndex];

                if (!TimeOnly.TryParseExact(
                    mealPreview.Time,
                    "HH:mm",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var mealTime))
                {
                    throw new ArgumentException(
                        $"Horário inválido na refeição {mealPreview.Name}.");
                }

                var meal = new Meal
                {
                    Name = mealPreview.Name.Trim(),
                    Time = mealTime,
                    SortOrder = mealIndex,
                    Foods = mealPreview.Foods
                        .Where(food => !string.IsNullOrWhiteSpace(food))
                        .Select((food, foodIndex) => new MealFood
                        {
                            Description = food.Trim(),
                            SortOrder = foodIndex
                        })
                        .ToList()
                };

                newDiet.Meals.Add(meal);
            }

            _db.Diets.Add(newDiet);

            await _db.SaveChangesAsync(ct);

            await transaction.CommitAsync(ct);

            // Recupera a dieta já salva no mesmo formato utilizado
            // pelo endpoint GET /api/diet/current.
            return await GetCurrentAsync(ct);
        }
        catch (DbUpdateException ex)
        {
            await transaction.RollbackAsync(ct);

            Console.WriteLine("ERRO AO SALVAR A DIETA:");
            Console.WriteLine(ex.InnerException?.Message);
            Console.WriteLine(ex.GetBaseException().Message);

            throw;
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }

    // Converte a entidade para o DTO utilizado pelo front-end.
    private static DietResponse ToResponse(
        Diet diet,
        HashSet<int> completedMealIds)
    {
        return new DietResponse
        {
            Id = diet.Id,
            Goal = diet.Goal,
            DailyCalories = diet.DailyCalories,
            ProteinGoalG = diet.ProteinGoalG,
            IsActive = diet.IsActive,

            Meals = diet.Meals.Select(meal => new MealResponse
            {
                Id = meal.Id,
                Name = meal.Name,
                Time = meal.Time.ToString("HH:mm"),
                CompletedToday = completedMealIds.Contains(meal.Id),

                Foods = meal.Foods.Select(food => new MealFoodResponse
                {
                    Id = food.Id,
                    Description = food.Description
                }).ToList()
            }).ToList()
        };
    }
}
