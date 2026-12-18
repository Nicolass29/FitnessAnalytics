
using ClosedXML.Excel;
using FitnessAnalytics.Server.Data;
using FitnessAnalytics.Server.Dtos.Workouts.Import;
using FitnessAnalytics.Server.Models;
using FitnessAnalytics.Server.Spreadsheets;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Data;
namespace FitnessAnalytics.Server.Services;

public class WorkoutImportService : IWorkoutImportService
{
    private readonly ApiContext _db;
    private readonly ICurrentUserService _currentUser;

    public WorkoutImportService(
        ApiContext db,
        ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }


    public async Task<WorkoutImportPreviewResponse> PreviewAsync(
        Stream fileStream,
        CancellationToken ct)
    {
        using var workbook = ImportWorkbook.Open(fileStream, ct);
        ct.ThrowIfCancellationRequested();

        var response = new WorkoutImportPreviewResponse();

        var workoutsSheet = GetRequiredSheet(
            workbook,
            WorkoutSheetLayout.WorkoutsSheet);

        var exercisesSheet = GetRequiredSheet(
            workbook,
            WorkoutSheetLayout.ExercisesSheet);

        ValidateWorkoutHeaders(workoutsSheet);
        ValidateExerciseHeaders(exercisesSheet);

        var userId = await _currentUser.GetUserIdAsync(ct);

        // 1. Busca os exercícios cadastrados.
        var catalogExercises = await CatalogFor(userId)
            .AsNoTracking()
            .Select(e => new
            {
                e.Id,
                e.Name,
                e.Type
            })
            .ToListAsync(ct);

        var exerciseLookup = catalogExercises
            .GroupBy(e => Normalize(e.Name))
            .ToDictionary(
                group => group.Key,
                group => group.First());

        // 2. Busca os treinos existentes e suas versões atuais.
        // Incluímos também os inativos para evitar criar duplicidade.
        var existingWorkouts = await _db.Workouts
            .AsNoTracking()
            .Where(w => w.UserId == userId)
            .Include(w => w.Versions.Where(v => v.IsCurrent))
                .ThenInclude(v => v.Exercises)
                    .ThenInclude(e => e.Exercise)
            .ToListAsync(ct);

        var newExerciseNames = new Dictionary<
            string,
            (string Name, string Type)>();

        var workoutLookup =
            new Dictionary<string, WorkoutImportPreviewItem>();

        // --------------------------------------------------
        // 3. LEITURA DA ABA TREINOS
        // --------------------------------------------------

        var lastWorkoutRow = workoutsSheet.LastRowUsed()?.RowNumber()
                             ?? WorkoutSheetLayout.WorkoutsHeaderRow;

        for (var row = WorkoutSheetLayout.WorkoutsFirstDataRow;
             row <= lastWorkoutRow;
             row++)
        {
            ct.ThrowIfCancellationRequested();

            var name = GetCellText(
                workoutsSheet,
                row,
                WorkoutSheetLayout.WorkoutNameColumn);

            var focus = GetCellText(
                workoutsSheet,
                row,
                WorkoutSheetLayout.FocusColumn);

            if (string.IsNullOrWhiteSpace(name) &&
                string.IsNullOrWhiteSpace(focus))
            {
                continue;
            }

            var rowHasError = false;

            if (string.IsNullOrWhiteSpace(name))
            {
                AddError(response, WorkoutSheetLayout.WorkoutsSheet, row,
                    WorkoutSheetLayout.WorkoutNameHeader,
                    "O nome do treino é obrigatório.");

                rowHasError = true;
            }
            else if (name.Length > WorkoutSheetLayout.WorkoutNameMaxLength)
            {
                AddError(response, WorkoutSheetLayout.WorkoutsSheet, row,
                    WorkoutSheetLayout.WorkoutNameHeader,
                    $"O nome do treino deve ter no máximo {WorkoutSheetLayout.WorkoutNameMaxLength} caracteres.");

                rowHasError = true;
            }

            if (!string.IsNullOrWhiteSpace(focus) &&
                focus.Length > WorkoutSheetLayout.FocusMaxLength)
            {
                AddError(response, WorkoutSheetLayout.WorkoutsSheet, row,
                    WorkoutSheetLayout.FocusHeader,
                    $"O foco deve ter no máximo {WorkoutSheetLayout.FocusMaxLength} caracteres.");

                rowHasError = true;
            }

            if (rowHasError)
                continue;

            var normalizedName = Normalize(name);

            if (workoutLookup.ContainsKey(normalizedName))
            {
                AddError(response, WorkoutSheetLayout.WorkoutsSheet, row,
                    WorkoutSheetLayout.WorkoutNameHeader,
                    "Já existe outro treino com esse nome na planilha.");

                continue;
            }

            var workout = new WorkoutImportPreviewItem
            {
                Name = name,
                Focus = string.IsNullOrWhiteSpace(focus) ? null : focus
            };

            workoutLookup.Add(normalizedName, workout);
            response.Workouts.Add(workout);
        }

        // --------------------------------------------------
        // 4. LEITURA DA ABA EXERCÍCIOS
        // --------------------------------------------------

        var lastExerciseRow = exercisesSheet.LastRowUsed()?.RowNumber()
                              ?? WorkoutSheetLayout.ExercisesHeaderRow;

        var exercisesByWorkout =
            new Dictionary<string, HashSet<string>>();

        for (var row = WorkoutSheetLayout.ExercisesFirstDataRow;
             row <= lastExerciseRow;
             row++)
        {
            ct.ThrowIfCancellationRequested();

            var workoutName = GetCellText(exercisesSheet, row,
                WorkoutSheetLayout.ExerciseWorkoutColumn);

            var exerciseName = GetCellText(exercisesSheet, row,
                WorkoutSheetLayout.ExerciseNameColumn);

            var exerciseType = GetCellText(exercisesSheet, row,
                WorkoutSheetLayout.ExerciseTypeColumn);

            var targetSetsText = GetCellText(exercisesSheet, row,
                WorkoutSheetLayout.TargetSetsColumn);

            var targetReps = GetCellText(exercisesSheet, row,
                WorkoutSheetLayout.TargetRepsColumn);

            var restSecondsText = GetCellText(exercisesSheet, row,
                WorkoutSheetLayout.RestSecondsColumn);

            var durationText = GetCellText(exercisesSheet, row,
                WorkoutSheetLayout.TargetDurationColumn);

            var distanceText = GetCellText(exercisesSheet, row,
                WorkoutSheetLayout.TargetDistanceColumn);

            var speedText = GetCellText(exercisesSheet, row,
                WorkoutSheetLayout.TargetSpeedColumn);

            var inclineText = GetCellText(exercisesSheet, row,
                WorkoutSheetLayout.TargetInclineColumn);

            var sortOrderText = GetCellText(exercisesSheet, row,
                WorkoutSheetLayout.SortOrderColumn);

            var values = new[]
            {
            workoutName, exerciseName, exerciseType,
            targetSetsText, targetReps, restSecondsText,
            durationText, distanceText, speedText,
            inclineText, sortOrderText
        };

            if (values.All(string.IsNullOrWhiteSpace))
                continue;

            var rowHasError = false;

            // Treino relacionado.
            WorkoutImportPreviewItem? workout = null;

            if (string.IsNullOrWhiteSpace(workoutName))
            {
                AddError(response, WorkoutSheetLayout.ExercisesSheet, row,
                    WorkoutSheetLayout.ExerciseWorkoutHeader,
                    "O nome do treino é obrigatório.");

                rowHasError = true;
            }
            else if (workoutLookup.TryGetValue(
                         Normalize(workoutName), out var foundWorkout))
            {
                workout = foundWorkout;
            }
            else
            {
                AddError(response, WorkoutSheetLayout.ExercisesSheet, row,
                    WorkoutSheetLayout.ExerciseWorkoutHeader,
                    $"O treino '{workoutName}' não foi encontrado na aba Treinos.");

                rowHasError = true;
            }

            // Nome do exercício.
            if (string.IsNullOrWhiteSpace(exerciseName))
            {
                AddError(response, WorkoutSheetLayout.ExercisesSheet, row,
                    WorkoutSheetLayout.ExerciseNameHeader,
                    "O nome do exercício é obrigatório.");

                rowHasError = true;
            }
            else if (exerciseName.Length >
                     WorkoutSheetLayout.ExerciseNameMaxLength)
            {
                AddError(response, WorkoutSheetLayout.ExercisesSheet, row,
                    WorkoutSheetLayout.ExerciseNameHeader,
                    $"O nome do exercício deve ter no máximo {WorkoutSheetLayout.ExerciseNameMaxLength} caracteres.");

                rowHasError = true;
            }

            // Tipo do exercício.
            if (!exerciseType.Equals("Strength",
                    StringComparison.OrdinalIgnoreCase) &&
                !exerciseType.Equals("Cardio",
                    StringComparison.OrdinalIgnoreCase))
            {
                AddError(response, WorkoutSheetLayout.ExercisesSheet, row,
                    WorkoutSheetLayout.ExerciseTypeHeader,
                    "O tipo deve ser Strength ou Cardio.");

                rowHasError = true;
            }
            else
            {
                exerciseType = exerciseType.Equals("Cardio",
                    StringComparison.OrdinalIgnoreCase)
                    ? "Cardio"
                    : "Strength";
            }

            // Ordem.
            var sortOrderValid = int.TryParse(
                sortOrderText,
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out var sortOrder);

            if (!sortOrderValid ||
                sortOrder < WorkoutSheetLayout.MinimumSortOrder)
            {
                AddError(response, WorkoutSheetLayout.ExercisesSheet, row,
                    WorkoutSheetLayout.SortOrderHeader,
                    $"A ordem deve ser um número maior ou igual a {WorkoutSheetLayout.MinimumSortOrder}.");

                rowHasError = true;
            }

            var targetSets = 0;
            var finalTargetReps = string.Empty;
            var restSeconds = 0;

            int? targetDurationSeconds = null;
            decimal? targetDistanceKm = null;
            decimal? targetSpeedKmh = null;
            decimal? targetInclinePercent = null;

            // Validações de musculação.
            if (exerciseType == "Strength")
            {
                var setsValid = int.TryParse(
                    targetSetsText,
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out targetSets);

                if (!setsValid ||
                    targetSets < WorkoutSheetLayout.MinimumTargetSets ||
                    targetSets > WorkoutSheetLayout.MaximumTargetSets)
                {
                    AddError(response, WorkoutSheetLayout.ExercisesSheet, row,
                        WorkoutSheetLayout.TargetSetsHeader,
                        $"As séries devem ser um número entre {WorkoutSheetLayout.MinimumTargetSets} e {WorkoutSheetLayout.MaximumTargetSets}.");

                    rowHasError = true;
                }

                if (string.IsNullOrWhiteSpace(targetReps))
                {
                    AddError(response, WorkoutSheetLayout.ExercisesSheet, row,
                        WorkoutSheetLayout.TargetRepsHeader,
                        "A quantidade de repetições é obrigatória.");

                    rowHasError = true;
                }
                else if (targetReps.Length >
                         WorkoutSheetLayout.TargetRepsMaxLength)
                {
                    AddError(response, WorkoutSheetLayout.ExercisesSheet, row,
                        WorkoutSheetLayout.TargetRepsHeader,
                        $"As repetições devem ter no máximo {WorkoutSheetLayout.TargetRepsMaxLength} caracteres.");

                    rowHasError = true;
                }

                var restValid = int.TryParse(
                    restSecondsText,
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out restSeconds);

                if (!restValid ||
                    restSeconds < WorkoutSheetLayout.MinimumRestSeconds ||
                    restSeconds > WorkoutSheetLayout.MaximumRestSeconds)
                {
                    AddError(response, WorkoutSheetLayout.ExercisesSheet, row,
                        WorkoutSheetLayout.RestSecondsHeader,
                        $"O descanso deve ser um número entre {WorkoutSheetLayout.MinimumRestSeconds} e {WorkoutSheetLayout.MaximumRestSeconds} segundos.");

                    rowHasError = true;
                }

                finalTargetReps = targetReps;

                if (!string.IsNullOrWhiteSpace(durationText) ||
                    !string.IsNullOrWhiteSpace(distanceText) ||
                    !string.IsNullOrWhiteSpace(speedText) ||
                    !string.IsNullOrWhiteSpace(inclineText))
                {
                    AddError(response, WorkoutSheetLayout.ExercisesSheet, row,
                        WorkoutSheetLayout.TargetDurationHeader,
                        "Exercícios Strength não devem possuir dados de cardio.");

                    rowHasError = true;
                }
            }

            // Validações de cardio.
            else if (exerciseType == "Cardio")
            {
                if (!TryParseDecimal(durationText, out var durationMinutes) ||
                    durationMinutes <= 0 ||
                    durationMinutes * 60 > int.MaxValue ||
                    decimal.Truncate(durationMinutes * 60) != durationMinutes * 60)
                {
                    AddError(response, WorkoutSheetLayout.ExercisesSheet, row,
                        WorkoutSheetLayout.TargetDurationHeader,
                        "A duração do cardio deve ser maior que zero e representar uma quantidade válida de segundos.");

                    rowHasError = true;
                }
                else
                {
                    targetDurationSeconds = (int)(durationMinutes * 60);
                }

                if (!string.IsNullOrWhiteSpace(distanceText))
                {
                    if (!TryParseDecimal(distanceText, out var distance) ||
                        distance < 0)
                    {
                        AddError(response, WorkoutSheetLayout.ExercisesSheet, row,
                            WorkoutSheetLayout.TargetDistanceHeader,
                            "A distância deve ser um número maior ou igual a zero.");

                        rowHasError = true;
                    }
                    else
                    {
                        targetDistanceKm = distance;
                    }
                }

                if (!string.IsNullOrWhiteSpace(speedText))
                {
                    if (!TryParseDecimal(speedText, out var speed) ||
                        speed < 0)
                    {
                        AddError(response, WorkoutSheetLayout.ExercisesSheet, row,
                            WorkoutSheetLayout.TargetSpeedHeader,
                            "A velocidade deve ser um número maior ou igual a zero.");

                        rowHasError = true;
                    }
                    else
                    {
                        targetSpeedKmh = speed;
                    }
                }

                if (!string.IsNullOrWhiteSpace(inclineText))
                {
                    if (!TryParseDecimal(inclineText, out var incline) ||
                        incline < 0)
                    {
                        AddError(response, WorkoutSheetLayout.ExercisesSheet, row,
                            WorkoutSheetLayout.TargetInclineHeader,
                            "A inclinação deve ser um número maior ou igual a zero.");

                        rowHasError = true;
                    }
                    else
                    {
                        targetInclinePercent = incline;
                    }
                }

                if (!string.IsNullOrWhiteSpace(targetSetsText) ||
                    !string.IsNullOrWhiteSpace(targetReps) ||
                    !string.IsNullOrWhiteSpace(restSecondsText))
                {
                    AddError(response, WorkoutSheetLayout.ExercisesSheet, row,
                        WorkoutSheetLayout.TargetSetsHeader,
                        "Exercícios Cardio não devem possuir séries, repetições ou descanso.");

                    rowHasError = true;
                }
            }

            if (rowHasError)
                continue;

            var normalizedWorkoutName = Normalize(workoutName);
            var normalizedExerciseName = Normalize(exerciseName);

            // Verifica duplicidade no mesmo treino.
            if (!exercisesByWorkout.TryGetValue(
                    normalizedWorkoutName, out var exercisesInWorkout))
            {
                exercisesInWorkout = new HashSet<string>();

                exercisesByWorkout.Add(
                    normalizedWorkoutName, exercisesInWorkout);
            }

            if (!exercisesInWorkout.Add(normalizedExerciseName))
            {
                AddError(response, WorkoutSheetLayout.ExercisesSheet, row,
                    WorkoutSheetLayout.ExerciseNameHeader,
                    "Esse exercício já foi informado nesse treino.");

                continue;
            }

            // Verifica o catálogo.
            int? exerciseId = null;
            string finalExerciseName;
            bool willBeCreated;

            if (exerciseLookup.TryGetValue(
                    normalizedExerciseName, out var catalogExercise))
            {
                exerciseId = catalogExercise.Id;
                finalExerciseName = catalogExercise.Name;
                willBeCreated = false;

                if (!catalogExercise.Type.Equals(
                        exerciseType, StringComparison.OrdinalIgnoreCase))
                {
                    AddError(response, WorkoutSheetLayout.ExercisesSheet, row,
                        WorkoutSheetLayout.ExerciseTypeHeader,
                        $"O exercício '{catalogExercise.Name}' já existe no catálogo como '{catalogExercise.Type}'.");

                    continue;
                }
            }
            else
            {
                if (newExerciseNames.TryGetValue(
                        normalizedExerciseName, out var existingNewExercise))
                {
                    finalExerciseName = existingNewExercise.Name;

                    if (!existingNewExercise.Type.Equals(
                            exerciseType, StringComparison.OrdinalIgnoreCase))
                    {
                        AddError(response, WorkoutSheetLayout.ExercisesSheet, row,
                            WorkoutSheetLayout.ExerciseTypeHeader,
                            "O mesmo exercício novo foi informado com tipos diferentes.");

                        continue;
                    }
                }
                else
                {
                    finalExerciseName = exerciseName;

                    newExerciseNames.Add(
                        normalizedExerciseName,
                        (finalExerciseName, exerciseType));
                }

                willBeCreated = true;
            }

            workout!.Exercises.Add(new WorkoutExerciseImportItem
            {
                ExerciseId = exerciseId,
                ExerciseName = finalExerciseName,
                WillBeCreated = willBeCreated,
                Type = exerciseType,
                TargetSets = targetSets,
                TargetReps = finalTargetReps,
                RestSeconds = restSeconds,
                TargetDurationSeconds = targetDurationSeconds,
                TargetDistanceKm = targetDistanceKm,
                TargetSpeedKmh = targetSpeedKmh,
                TargetInclinePercent = targetInclinePercent,
                SortOrder = sortOrder,
                ExcelRow = row
            });
        }

        // --------------------------------------------------
        // 5. VERIFICA TREINOS SEM EXERCÍCIOS
        // --------------------------------------------------

        foreach (var workout in response.Workouts)
        {
            workout.ExerciseCount = workout.Exercises.Count;

            if (workout.ExerciseCount == 0)
            {
                AddError(response, WorkoutSheetLayout.WorkoutsSheet, 0,
                    WorkoutSheetLayout.WorkoutNameHeader,
                    $"O treino '{workout.Name}' não possui exercícios válidos associados.");
            }
        }

        // --------------------------------------------------
        // 6. COMPARA A PLANILHA COM O BANCO
        // --------------------------------------------------

        foreach (var importedWorkout in response.Workouts)
        {
            ct.ThrowIfCancellationRequested();
            var existingWorkout = existingWorkouts.FirstOrDefault(w =>
                Normalize(w.Name) == Normalize(importedWorkout.Name));

            // Treino não existe: será criado com versão 1.
            if (existingWorkout == null)
            {
                importedWorkout.Action = "Create";
                importedWorkout.NextVersionNumber = 1;

                continue;
            }

            importedWorkout.WorkoutId = existingWorkout.Id;

            // Não permite importar automaticamente um treino inativo.
            if (!existingWorkout.IsActive)
            {
                AddError(response, WorkoutSheetLayout.WorkoutsSheet, 0,
                    WorkoutSheetLayout.WorkoutNameHeader,
                    $"O treino '{importedWorkout.Name}' já existe, mas está inativo. É necessário reativá-lo antes da importação.");

                continue;
            }

            var currentVersion = existingWorkout.Versions
                .SingleOrDefault(v => v.IsCurrent);

            if (currentVersion == null)
            {
                AddError(response, WorkoutSheetLayout.WorkoutsSheet, 0,
                    WorkoutSheetLayout.WorkoutNameHeader,
                    $"O treino '{importedWorkout.Name}' está ativo, mas não possui uma versão atual cadastrada.");

                continue;
            }

            importedWorkout.CurrentVersionId = currentVersion.Id;
            importedWorkout.CurrentVersionNumber = currentVersion.VersionNumber;

            var hasChanges = !HasSameExercises(
                importedWorkout.Exercises,
                currentVersion.Exercises);

            if (!hasChanges)
            {
                importedWorkout.Action = "NoChanges";
                importedWorkout.NextVersionNumber = null;
            }
            else
            {
                importedWorkout.Action = "NewVersion";
                importedWorkout.NextVersionNumber =
                    currentVersion.VersionNumber + 1;
            }
        }

        // --------------------------------------------------
        // 7. FINALIZA A RESPOSTA
        // --------------------------------------------------

        response.TotalWorkouts = response.Workouts.Count;

        response.TotalExercises = response.Workouts
            .Sum(w => w.Exercises.Count);

        response.TotalErrors = response.Errors.Count;

        response.IsValid =
            response.TotalWorkouts > 0 &&
            response.TotalErrors == 0;

        return response;
    }



    private IQueryable<Exercise> CatalogFor(int userId) => _db.Exercises
        .Where(e => e.OwnerId == userId || (e.OwnerId == null &&
            (_db.WorkoutExercises.Any(item => item.ExerciseId == e.Id && item.Workout.UserId == userId)
             || _db.WorkoutVersionExercises.Any(item => item.ExerciseId == e.Id && item.WorkoutVersion.Workout.UserId == userId)
             || _db.SetLogs.Any(set => set.ExerciseId == e.Id && set.Session.UserId == userId))))
        .OrderByDescending(e => e.OwnerId.HasValue).ThenBy(e => e.Id);

    public async Task<WorkoutImportResultResponse> ImportAsync(
        Stream fileStream,
        CancellationToken ct)
    {
        var userId = await _currentUser.GetUserIdAsync(ct);

        await using var transaction =
            _db.Database.CurrentTransaction is null
                ? await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;

        try
        {
            // 1. Valida a planilha e identifica as ações de cada treino.
            var preview = await PreviewAsync(fileStream, ct);

            if (!preview.IsValid)
            {
                if (transaction is not null) await transaction.RollbackAsync(ct);

                return new WorkoutImportResultResponse
                {
                    IsValid = false,
                    Message = "A importação possui erros. Corrija o arquivo antes de continuar.",
                    TotalWorkouts = preview.TotalWorkouts,
                    TotalExercises = preview.TotalExercises,
                    Errors = preview.Errors.ToList()
                };
            }

            // 2. Busca os treinos existentes do usuário.
            var existingWorkouts = await _db.Workouts
                .Where(w => w.UserId == userId)
                .Include(w => w.Versions.Where(v => v.IsCurrent))
                .ToListAsync(ct);

            var workoutLookup = existingWorkouts
                .GroupBy(w => Normalize(w.Name))
                .ToDictionary(
                    group => group.Key,
                    group => group.First());

            // 3. Valida se o estado do banco continua igual ao da prévia.
            foreach (var previewWorkout in preview.Workouts)
            {
                var normalizedName = Normalize(previewWorkout.Name);

                workoutLookup.TryGetValue(
                    normalizedName,
                    out var existingWorkout);

                if (previewWorkout.Action == "Create")
                {
                    if (existingWorkout != null)
                    {
                        throw new InvalidOperationException(
                            $"O treino '{previewWorkout.Name}' foi cadastrado após a prévia. Gere uma nova prévia.");
                    }

                    continue;
                }

                if (existingWorkout == null || !existingWorkout.IsActive)
                {
                    throw new InvalidOperationException(
                        $"O treino '{previewWorkout.Name}' não está mais disponível. Gere uma nova prévia.");
                }

                var currentVersion = existingWorkout.Versions
                    .SingleOrDefault(v => v.IsCurrent);

                if (currentVersion == null ||
                    currentVersion.Id != previewWorkout.CurrentVersionId)
                {
                    throw new InvalidOperationException(
                        $"A versão atual do treino '{previewWorkout.Name}' foi alterada após a prévia. Gere uma nova prévia.");
                }

                // Focus pertence ao Workout, não à versão.
                existingWorkout.Focus = previewWorkout.Focus;

                // Encerra a versão anterior somente quando haverá uma nova.
                if (previewWorkout.Action == "NewVersion")
                {
                    currentVersion.IsCurrent = false;
                }
            }

            // 4. Salva o encerramento das versões anteriores.
            // Isso precisa acontecer antes de inserir as novas versões,
            // por causa do índice único de versão atual.
            await _db.SaveChangesAsync(ct);

            // 5. Carrega o catálogo de exercícios.
            var catalogExercises = await CatalogFor(userId)
                .ToListAsync(ct);

            var exerciseLookup = catalogExercises
                .GroupBy(e => Normalize(e.Name))
                .ToDictionary(
                    group => group.Key,
                    group => group.First());

            var importedWorkouts = 0;
            var importedExercises = 0;

            var ignoredWorkouts = preview.Workouts
                .Where(w => w.Action == "NoChanges")
                .Select(w => w.Name)
                .ToList();

            // 6. Processa os treinos que precisam ser criados
            // ou receber uma nova versão.
            foreach (var previewWorkout in preview.Workouts)
            {
                ct.ThrowIfCancellationRequested();

                if (previewWorkout.Action == "NoChanges")
                    continue;

                Workout workout;

                if (previewWorkout.Action == "Create")
                {
                    workout = new Workout
                    {
                        UserId = userId,
                        Name = previewWorkout.Name,
                        Focus = previewWorkout.Focus,
                        IsActive = true
                    };
                }
                else
                {
                    workout = workoutLookup[
                        Normalize(previewWorkout.Name)];
                }

                var version = new WorkoutVersion
                {
                    Workout = workout,
                    VersionNumber = previewWorkout.NextVersionNumber!.Value,
                    IsCurrent = true,
                    CreatedAt = DateTimeOffset.UtcNow
                };

                // 7. Monta os exercícios da nova versão.
                foreach (var previewExercise in previewWorkout.Exercises)
                {
                    ct.ThrowIfCancellationRequested();
                    var normalizedExerciseName =
                        Normalize(previewExercise.ExerciseName);

                    if (!exerciseLookup.TryGetValue(
                            normalizedExerciseName,
                            out var exercise))
                    {
                        exercise = new Exercise
                        {
                            OwnerId = userId,
                            Name = previewExercise.ExerciseName,
                            Type = previewExercise.Type
                        };

                        _db.Exercises.Add(exercise);

                        exerciseLookup.Add(
                            normalizedExerciseName,
                            exercise);
                    }

                    var versionExercise = new WorkoutVersionExercise
                    {
                        Exercise = exercise,

                        TargetSets = previewExercise.TargetSets,
                        TargetReps = previewExercise.TargetReps,
                        RestSeconds = previewExercise.RestSeconds,

                        TargetDurationSeconds =
                            previewExercise.TargetDurationSeconds,

                        TargetDistanceKm =
                            previewExercise.TargetDistanceKm,

                        TargetSpeedKmh =
                            previewExercise.TargetSpeedKmh,

                        TargetInclinePercent =
                            previewExercise.TargetInclinePercent,

                        SortOrder = previewExercise.SortOrder
                    };

                    version.Exercises.Add(versionExercise);

                    importedExercises++;
                }

                // 8. Vincula a versão ao treino.
                workout.Versions.Add(version);

                if (previewWorkout.Action == "Create")
                {
                    _db.Workouts.Add(workout);
                }
                else
                {
                    _db.WorkoutVersions.Add(version);
                }

                importedWorkouts++;
            }

            // Registra a importação mesmo quando a ficha já coincide com a versão atual.
            var user = await _db.Users.SingleAsync(user => user.Id == userId, ct);
            user.WorkoutsImported = true;

            // 9. Persiste as novas versões, treinos e exercícios.
            await _db.SaveChangesAsync(ct);

            // 10. Confirma a transação.
            if (transaction is not null) await transaction.CommitAsync(ct);

            return new WorkoutImportResultResponse
            {
                IsValid = true,
                Message = "Importação concluída com sucesso!",
                TotalWorkouts = preview.TotalWorkouts,
                TotalExercises = preview.TotalExercises,
                ImportedWorkouts = importedWorkouts,
                ImportedExercises = importedExercises,
                IgnoredWorkouts = ignoredWorkouts.Count,
                IgnoredWorkoutNames = ignoredWorkouts
            };
        }
        catch
        {
            if (transaction is not null) await transaction.RollbackAsync(ct);
            throw;
        }
    }



    // --------------------------------------------------
    // HELPERS
    // --------------------------------------------------

    private static bool HasSameExercises(
        List<WorkoutExerciseImportItem> importedExercises,
        List<WorkoutVersionExercise> currentExercises)
    {
        if (importedExercises.Count != currentExercises.Count)
            return false;

        var imported = importedExercises
            .OrderBy(e => e.SortOrder)
            .ToList();

        var current = currentExercises
            .OrderBy(e => e.SortOrder)
            .ToList();

        for (var i = 0; i < imported.Count; i++)
        {
            var importedExercise = imported[i];
            var currentExercise = current[i];

            var sameExercise =
                importedExercise.ExerciseId.HasValue
                    ? importedExercise.ExerciseId.Value == currentExercise.ExerciseId
                    : Normalize(importedExercise.ExerciseName) ==
                      Normalize(currentExercise.Exercise.Name);

            if (!sameExercise ||
                !string.Equals(importedExercise.Type,
                    currentExercise.Exercise.Type,
                    StringComparison.OrdinalIgnoreCase) ||
                importedExercise.TargetSets != currentExercise.TargetSets ||
                importedExercise.TargetReps != currentExercise.TargetReps ||
                importedExercise.RestSeconds != currentExercise.RestSeconds ||
                importedExercise.SortOrder != currentExercise.SortOrder ||
                importedExercise.TargetDurationSeconds != currentExercise.TargetDurationSeconds ||
                importedExercise.TargetDistanceKm != currentExercise.TargetDistanceKm ||
                importedExercise.TargetSpeedKmh != currentExercise.TargetSpeedKmh ||
                importedExercise.TargetInclinePercent != currentExercise.TargetInclinePercent)
            {
                return false;
            }
        }

        return true;
    }

    private static IXLWorksheet GetRequiredSheet(
        XLWorkbook workbook,
        string sheetName)
    {
        var sheet = workbook.Worksheets
            .FirstOrDefault(w => w.Name.Equals(
                sheetName,
                StringComparison.OrdinalIgnoreCase));

        if (sheet == null)
        {
            throw new InvalidDataException(
                $"A aba obrigatória '{sheetName}' não foi encontrada.");
        }

        return sheet;
    }

    private static void ValidateWorkoutHeaders(IXLWorksheet sheet)
    {
        ValidateHeader(
            sheet,
            WorkoutSheetLayout.WorkoutsHeaderRow,
            WorkoutSheetLayout.WorkoutNameColumn,
            WorkoutSheetLayout.WorkoutNameHeader);

        ValidateHeader(
            sheet,
            WorkoutSheetLayout.WorkoutsHeaderRow,
            WorkoutSheetLayout.FocusColumn,
            WorkoutSheetLayout.FocusHeader);
    }

    private static void ValidateExerciseHeaders(IXLWorksheet sheet)
    {
        ValidateHeader(sheet, 1,
            WorkoutSheetLayout.ExerciseWorkoutColumn,
            WorkoutSheetLayout.ExerciseWorkoutHeader);

        ValidateHeader(sheet, 1,
            WorkoutSheetLayout.ExerciseNameColumn,
            WorkoutSheetLayout.ExerciseNameHeader);

        ValidateHeader(sheet, 1,
            WorkoutSheetLayout.ExerciseTypeColumn,
            WorkoutSheetLayout.ExerciseTypeHeader);

        ValidateHeader(sheet, 1,
            WorkoutSheetLayout.TargetSetsColumn,
            WorkoutSheetLayout.TargetSetsHeader);

        ValidateHeader(sheet, 1,
            WorkoutSheetLayout.TargetRepsColumn,
            WorkoutSheetLayout.TargetRepsHeader);

        ValidateHeader(sheet, 1,
            WorkoutSheetLayout.RestSecondsColumn,
            WorkoutSheetLayout.RestSecondsHeader);

        ValidateHeader(sheet, 1,
            WorkoutSheetLayout.TargetDurationColumn,
            WorkoutSheetLayout.TargetDurationHeader);

        ValidateHeader(sheet, 1,
            WorkoutSheetLayout.TargetDistanceColumn,
            WorkoutSheetLayout.TargetDistanceHeader);

        ValidateHeader(sheet, 1,
            WorkoutSheetLayout.TargetSpeedColumn,
            WorkoutSheetLayout.TargetSpeedHeader);

        ValidateHeader(sheet, 1,
            WorkoutSheetLayout.TargetInclineColumn,
            WorkoutSheetLayout.TargetInclineHeader);

        ValidateHeader(sheet, 1,
            WorkoutSheetLayout.SortOrderColumn,
            WorkoutSheetLayout.SortOrderHeader);
    }

    private static void ValidateHeader(
        IXLWorksheet sheet,
        int row,
        int column,
        string expectedHeader)
    {
        var actualHeader = GetCellText(sheet, row, column);

        if (!actualHeader.Equals(
                expectedHeader,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException(
                $"Cabeçalho inválido na aba '{sheet.Name}', coluna {column}. " +
                $"Esperado: '{expectedHeader}'. Encontrado: '{actualHeader}'.");
        }
    }

    private static string GetCellText(
        IXLWorksheet sheet,
        int row,
        int column)
    {
        return sheet.Cell(row, column)
            .GetFormattedString()
            .Trim();
    }

    private static string Normalize(string value)
    {
        return value.Trim().ToUpperInvariant();
    }

    private static bool TryParseDecimal(
        string value,
        out decimal result)
    {
        // Valores com vírgula são interpretados no padrão brasileiro.
        if (value.Contains(','))
        {
            return decimal.TryParse(
                value,
                NumberStyles.Number,
                CultureInfo.GetCultureInfo("pt-BR"),
                out result);
        }

        // Valores com ponto são interpretados no padrão internacional.
        return decimal.TryParse(
            value,
            NumberStyles.Number,
            CultureInfo.InvariantCulture,
            out result);
    }

    private static void AddError(
        WorkoutImportPreviewResponse response,
        string sheet,
        int row,
        string column,
        string message)
    {
        response.Errors.Add(new WorkoutImportError
        {
            Sheet = sheet,
            Row = row,
            Column = column,
            Message = message
        });
    }
}
