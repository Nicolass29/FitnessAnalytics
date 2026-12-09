import { useState } from 'react';
import { CheckCircle2, Clock, Download, Utensils } from 'lucide-react';
import { getApiError } from '../../service/Api';
import { exportCurrentDiet } from '../../service/nutrition';

export default function CurrentDiet({
    diet,
    error,
    loading,
    disabled,
    pendingMealId,
    feedback,
    onToggleMeal,
    onRetry,
}) {
    const [downloading, setDownloading] = useState(false);
    const [downloadError, setDownloadError] = useState(null);

    async function handleExport() {
        setDownloading(true);
        setDownloadError(null);

        try {
            if (!(await exportCurrentDiet())) setDownloadError('Nenhuma dieta ativa para exportar.');
        } catch (error) {
            setDownloadError(getApiError(error, 'Não foi possível exportar a dieta.'));
        } finally {
            setDownloading(false);
        }
    }

    const meals = diet?.meals ?? [];
    const completedCount = meals.filter((meal) => meal.completedToday).length;

    return (
        <section className="section-panel">
            <div className="flex flex-wrap items-center justify-between gap-3">
                <div className="flex items-center gap-2">
                    <Utensils size={20} className="text-accent" aria-hidden="true" />
                    <h2 className="text-xl font-semibold">Plano de refeições</h2>
                </div>
                {diet && (
                    <button
                        type="button"
                        onClick={handleExport}
                        disabled={disabled || downloading}
                        className="inline-flex items-center gap-2 rounded-lg border border-slate-700 px-3 py-2 text-sm text-white hover:bg-slate-800 disabled:opacity-50"
                    >
                        <Download size={16} aria-hidden="true" />
                        {downloading ? 'Exportando…' : 'Exportar dieta'}
                    </button>
                )}
            </div>

            {!diet && loading && <p role="status" className="mt-4 text-sm text-slate-400">Carregando dieta…</p>}
            {!loading && error && (
                <div className="mt-4 flex flex-wrap items-center gap-3 text-sm">
                    <p role="alert" className="text-red-400">{error}</p>
                    <button type="button" onClick={onRetry} disabled={disabled} className="text-accent underline disabled:opacity-50">
                        Tentar novamente
                    </button>
                </div>
            )}
            {!diet && !loading && !error && (
                <div className="mt-4 space-y-3">
                    <p className="text-sm text-slate-400">Você ainda não tem uma dieta ativa. Importe uma planilha para definir suas metas e refeições.</p>
                    <a href="#configurar-dieta" className="inline-flex rounded-xl bg-accent-fill px-4 py-2.5 text-sm font-semibold text-on-accent hover:bg-accent-hover">
                        Configurar dieta
                    </a>
                </div>
            )}

            {diet && (
                <>
                    <dl className="my-5 grid grid-cols-2 gap-3 xl:grid-cols-4">
                        <div className="rounded-lg bg-slate-800/70 p-3">
                            <dt className="text-sm text-slate-400">Objetivo</dt>
                            <dd className="mt-1 font-medium text-white">{diet.goal}</dd>
                        </div>
                        <div className="rounded-lg bg-slate-800/70 p-3">
                            <dt className="text-sm text-slate-400">Calorias diárias</dt>
                            <dd className="mt-1 font-medium text-white">
                                {diet.dailyCalories == null ? '—' : `${diet.dailyCalories.toLocaleString('pt-BR')} kcal`}
                            </dd>
                        </div>
                        <div className="rounded-lg bg-slate-800/70 p-3">
                            <dt className="text-sm text-slate-400">Meta de proteína</dt>
                            <dd className="mt-1 font-medium text-white">
                                {diet.proteinGoalG > 0 ? `${diet.proteinGoalG} g` : '—'}
                            </dd>
                        </div>
                        <div className="rounded-lg bg-slate-800/70 p-3">
                            <dt className="text-sm text-slate-400">Concluídas hoje</dt>
                            <dd className="mt-1 font-medium text-white">
                                {completedCount} de {meals.length}
                            </dd>
                        </div>
                    </dl>

                    {meals.length === 0 ? (
                        <p className="text-sm text-slate-400">Nenhuma refeição planejada nesta dieta.</p>
                    ) : (
                        <ul className="divide-y divide-slate-800 rounded-xl border border-slate-800">
                            {meals.map((meal) => (
                                <li key={meal.id} className="grid gap-3 px-4 py-4 lg:grid-cols-[minmax(8rem,1fr)_2fr_auto] lg:gap-5">
                                    <div className="min-w-0">
                                        <h3 className="font-semibold">{meal.name}</h3>
                                        <time dateTime={meal.time} className="mt-1 flex items-center gap-1.5 text-sm text-slate-400">
                                            <Clock size={14} aria-hidden="true" /> {meal.time}
                                        </time>
                                    </div>
                                    {meal.foods?.length > 0 ? (
                                        <ul className="list-disc space-y-1 pl-4 text-sm text-slate-300">
                                            {meal.foods.map((food) => <li key={food.id}>{food.description}</li>)}
                                        </ul>
                                    ) : <p className="text-sm text-slate-400">Sem alimentos no plano</p>}
                                    <div className="flex flex-wrap items-center gap-2 lg:justify-end">
                                        {meal.completedToday ? (
                                            <span className="inline-flex items-center gap-1.5 rounded-md bg-success-soft px-2 py-1 text-sm font-medium text-success">
                                                <CheckCircle2 size={14} aria-hidden="true" /> Concluída
                                            </span>
                                        ) : (
                                            <span className="px-2 py-1 text-sm text-slate-400">Pendente</span>
                                        )}
                                        <button
                                            type="button"
                                            onClick={() => onToggleMeal(meal)}
                                            disabled={disabled}
                                            aria-label={meal.completedToday ? `Desfazer registro de ${meal.name}` : `Registrar ${meal.name}`}
                                            className={`rounded-lg px-3 py-2 text-sm font-medium disabled:opacity-50 ${meal.completedToday
                                                ? 'border border-slate-700 text-slate-300 hover:bg-slate-800'
                                                : 'bg-accent-fill text-on-accent hover:bg-accent-hover'}`}
                                        >
                                            {pendingMealId === meal.id ? 'Salvando…' : meal.completedToday ? 'Desfazer' : 'Registrar'}
                                        </button>
                                    </div>
                                </li>
                            ))}
                        </ul>
                    )}
                </>
            )}

            {feedback && (
                <p role={feedback.error ? 'alert' : 'status'} className={`mt-4 text-sm ${feedback.error ? 'text-red-400' : 'text-success'}`}>
                    {feedback.text}
                </p>
            )}
            {downloadError && <p role="alert" className="mt-4 text-sm text-red-400">{downloadError}</p>}
        </section>
    );
}
