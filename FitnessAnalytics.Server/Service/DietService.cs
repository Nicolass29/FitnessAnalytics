using FitnessAnalytics.Server.Data;
using FitnessAnalytics.Server.Dtos.Diet;
using FitnessAnalytics.Server.Exceptions;
using FitnessAnalytics.Server.Models;
using FitnessAnalytics.Server.Services;
using Microsoft.EntityFrameworkCore;

namespace FitnessAnalytics.Server.Service
{
    public class DietService : IDietService
    {
        private readonly ApiContext _db;
        private readonly ICurrentUserService _currentUser;
        public DietService(ApiContext db, ICurrentUserService currentUser)
        {
            _db = db;
            _currentUser = currentUser;
        }
        public async Task<DietResponse> GetCurrentAsync(CancellationToken ct)
        {
            var userId = await _currentUser.GetUserIdAsync(ct);

            // Uma consulta traz dieta, refeições e alimentos, já ordenados
            var diet = await _db.Diets
                .AsNoTracking()
                .Include(d => d.Meals.OrderBy(m => m.SortOrder))
                    .ThenInclude(m => m.Foods.OrderBy(f => f.SortOrder))
                .FirstOrDefaultAsync(d => d.UserId == userId && d.IsActive, ct)
                ?? throw new NotFoundException("Nenhuma dieta ativa encontrada.");

            // Quais refeições desta dieta já foram concluídas hoje
            var today = DateOnly.FromDateTime(DateTime.Today);
            var mealIds = diet.Meals.Select(m => m.Id).ToList();

            var completedMealIds = await _db.MealLogs
                .AsNoTracking()
                .Where(l => mealIds.Contains(l.MealId) && l.Date == today)
                .Select(l => l.MealId)
                .ToListAsync(ct);

            return ToResponse(diet, completedMealIds.ToHashSet());
        }

        // ---------------------------------------------------------------
        // Métodos auxiliares
        // ---------------------------------------------------------------

        private static DietResponse ToResponse(Diet diet, HashSet<int> completedMealIds) => new()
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
