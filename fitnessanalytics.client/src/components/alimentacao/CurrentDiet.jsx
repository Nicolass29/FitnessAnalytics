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
            await exportCurrentDiet();
        } catch (error) {
            setDownloadError(getApiError(error, 'Não foi possível exportar a dieta.'));
        } finally {
            setDownloading(false);
        }
    }

    const completedCount = diet?.meals.filter((meal) => meal.completedToday).length;

    return (
        <section className="rounded-xl border border-slate-800 bg-slate-900 p-5">
            <div className="flex flex-wrap items-center justify-between gap-3">
                <div className="flex items-center gap-2">
                    <Utensils size={20} className="text-emerald-400" aria-hidden="true" />
                    <h2 className="text-xl font-bold text-white">Dieta atual</h2>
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
                    <button type="button" onClick={onRetry} disabled={disabled} className="text-emerald-400 underline disabled:opacity-50">
                        Tentar novamente
                    </button>
                </div>
            )}
            {!diet && !loading && !error && (
                <p className="mt-4 text-sm text-slate-400">
                    Nenhuma dieta ativa. Importe uma planilha para cadastrar sua dieta.
                </p>
            )}

            {diet && (
                <>
                    <dl className="my-5 grid grid-cols-2 gap-3 xl:grid-cols-4">
                        <div className="rounded-lg bg-slate-800/70 p-3">
                            <dt className="text-xs text-slate-400">Objetivo</dt>
                            <dd className="mt-1 font-medium text-white">{diet.goal}</dd>
                        </div>
                        <div className="rounded-lg bg-slate-800/70 p-3">
                            <dt className="text-xs text-slate-400">Calorias diárias</dt>
                            <dd className="mt-1 font-medium text-white">
                                {diet.dailyCalories.toLocaleString('pt-BR')} kcal
                            </dd>
                        </div>
                        <div className="rounded-lg bg-slate-800/70 p-3">
                            <dt className="text-xs text-slate-400">Meta de proteína</dt>
                            <dd className="mt-1 font-medium text-white">
                                {diet.proteinGoalG > 0 ? `${diet.proteinGoalG} g` : '—'}
                            </dd>
                        </div>
                        <div className="rounded-lg bg-slate-800/70 p-3">
                            <dt className="text-xs text-slate-400">Refeições concluídas hoje</dt>
                            <dd className="mt-1 font-medium text-white">
                                {completedCount} de {diet.meals.length}
                            </dd>
                        </div>
                    </dl>

                    {diet.meals.length === 0 ? (
                        <p className="text-sm text-slate-400">Nenhuma refeição planejada nesta dieta.</p>
                    ) : (
                        <div className="overflow-x-auto">
                            <table className="w-full min-w-[560px] text-left">
                                <thead>
                                    <tr className="border-b border-slate-800 text-xs uppercase text-slate-400">
                                        <th scope="col" className="px-3 py-3 font-medium">Refeição</th>
                                        <th scope="col" className="px-3 py-3 font-medium">Alimentos</th>
                                        <th scope="col" className="px-3 py-3 font-medium">Status</th>
                                        <th scope="col" className="px-3 py-3 text-right font-medium">Registro</th>
                                    </tr>
                                </thead>
                                <tbody>
                                    {diet.meals.map((meal) => (
                                        <tr key={meal.id} className="border-b border-slate-800/70 last:border-0">
                                            <th scope="row" className="px-3 py-4 font-medium text-white">
                                                {meal.name}
                                                <span className="mt-1 flex items-center gap-1.5 text-xs font-normal text-slate-400">
                                                    <Clock size={13} aria-hidden="true" />
                                                    {meal.time}
                                                </span>
                                            </th>
                                            <td className="px-3 py-4">
                                                {meal.foods.length > 0 ? (
                                                    <ul className="space-y-1 text-sm text-slate-400">
                                                        {meal.foods.map((food) => (
                                                            <li key={food.id}>{food.description}</li>
                                                        ))}
                                                    </ul>
                                                ) : <span className="text-sm text-slate-400">—</span>}
                                            </td>
                                            <td className="px-3 py-4">
                                                {meal.completedToday ? (
                                                    <span className="inline-flex items-center gap-1.5 rounded-full bg-emerald-500/10 px-2.5 py-1 text-xs font-medium text-emerald-400">
                                                        <CheckCircle2 size={13} aria-hidden="true" />
                                                        Concluída
                                                    </span>
                                                ) : (
                                                    <span className="rounded-full bg-slate-800 px-2.5 py-1 text-xs text-slate-400">
                                                        Pendente
                                                    </span>
                                                )}
                                            </td>
                                            <td className="px-3 py-4 text-right">
                                                <button
                                                    type="button"
                                                    onClick={() => onToggleMeal(meal)}
                                                    disabled={disabled}
                                                    aria-label={meal.completedToday ? `Desfazer registro de ${meal.name}` : `Registrar ${meal.name}`}
                                                    className={`rounded-lg px-3 py-2 text-xs font-medium disabled:opacity-50 ${meal.completedToday
                                                        ? 'border border-slate-700 text-slate-300 hover:bg-slate-800'
                                                        : 'bg-emerald-500 text-on-accent hover:bg-emerald-400'}`}
                                                >
                                                    {pendingMealId === meal.id ? 'Salvando…' : meal.completedToday ? 'Desfazer' : 'Registrar'}
                                                </button>
                                            </td>
                                        </tr>
                                    ))}
                                </tbody>
                            </table>
                        </div>
                    )}
                </>
            )}

            {feedback && (
                <p role={feedback.error ? 'alert' : 'status'} className={`mt-4 text-sm ${feedback.error ? 'text-red-400' : 'text-emerald-400'}`}>
                    {feedback.text}
                </p>
            )}
            {downloadError && <p role="alert" className="mt-4 text-sm text-red-400">{downloadError}</p>}
        </section>
    );
}
