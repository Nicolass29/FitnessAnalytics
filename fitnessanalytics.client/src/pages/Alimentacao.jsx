import { useEffect, useState } from 'react';
import { FileUp } from 'lucide-react';
import { useImportProgress } from '../auth/useImportProgress';
import CurrentDiet from '../components/alimentacao/CurrentDiet';
import MealSuggestions from '../components/alimentacao/MealSuggestions';
import DietAdherence from '../components/alimentacao/DietAdherence';
import ImportDiet from '../components/alimentacao/ImportDiet';
import PageHeading from '../components/layout/PageHeading';
import ImportSuccess from '../components/layout/ImportSuccess';
import { getApiError } from '../service/Api';
import {
    completeMeal,
    getCurrentDiet,
    getMealAdherence,
    importDiet,
    undoMealCompletion,
} from '../service/nutrition';

export default function Alimentacao() {
    const completeImport = useImportProgress();
    const [revision, setRevision] = useState(0);
    const [data, setData] = useState({ revision: -1, diet: null, adherence: null });
    const [pendingMealId, setPendingMealId] = useState(null);
    const [importing, setImporting] = useState(false);
    const [mealFeedback, setMealFeedback] = useState(null);
    const [importNotice, setImportNotice] = useState('');

    useEffect(() => {
        const controller = new AbortController();
        Promise.allSettled([
            getCurrentDiet(controller.signal),
            getMealAdherence(7, controller.signal),
        ]).then(([diet, adherence]) => {
            if (controller.signal.aborted) return;

            setData((current) => ({
                revision,
                diet: diet.status === 'fulfilled' ? diet.value : current.diet,
                adherence: adherence.value ?? null,
                dietError: diet.status === 'rejected'
                    ? getApiError(diet.reason, 'Não foi possível carregar a dieta.')
                    : null,
                adherenceError: adherence.status === 'rejected'
                    ? getApiError(adherence.reason, 'Não foi possível carregar a adesão.')
                    : null,
            }));
        });

        return () => controller.abort();
    }, [revision]);

    function refresh() {
        setRevision((current) => current + 1);
    }

    async function handleMealToggle(meal) {
        setPendingMealId(meal.id);
        setMealFeedback(null);

        try {
            if (meal.completedToday) {
                await undoMealCompletion(meal.id);
            } else {
                await completeMeal(meal.id);
            }

            setData((current) => current.diet ? ({
                ...current,
                diet: {
                    ...current.diet,
                    meals: (current.diet.meals ?? []).map((item) => item.id === meal.id
                        ? { ...item, completedToday: !meal.completedToday }
                        : item),
                },
            }) : current);
            setMealFeedback({
                text: meal.completedToday ? 'Registro desfeito.' : 'Refeição registrada.',
            });
            refresh();
        } catch (error) {
            setMealFeedback({
                text: getApiError(error, 'Não foi possível atualizar a refeição.'),
                error: true,
            });
            if (error.response?.status === 404) refresh();
        } finally {
            setPendingMealId(null);
        }
    }

    async function handleImport(file) {
        setImporting(true);

        try {
            const diet = await importDiet(file);
            setMealFeedback(null);
            setData((current) => ({ ...current, diet, dietError: null, adherence: null, adherenceError: null }));
            refresh();
            completeImport('hasActiveDiet');
            setImportNotice('Dieta importada. Seu plano de refeições já está disponível.');
        } finally {
            setImporting(false);
        }
    }

    const loading = data.revision !== revision;
    const saving = pendingMealId !== null || importing;
    const hasActiveDiet = Boolean(data.diet);

    return (
        <div className="page-content">
            <PageHeading
                title="Alimentação"
                description="Consulte o plano de refeições, registre o que comeu hoje e acompanhe a semana."
                actions={!loading && !hasActiveDiet && !data.dietError && (
                    <a href="#configurar-dieta" className="button-primary">
                        <FileUp size={17} aria-hidden="true" /> Configurar minha dieta
                    </a>
                )}
            />
            <ImportSuccess message={importNotice} />

            {hasActiveDiet && (
                <>
                    <CurrentDiet
                        diet={data.diet}
                        error={data.dietError}
                        loading={loading}
                        disabled={loading || saving}
                        pendingMealId={pendingMealId}
                        feedback={mealFeedback}
                        onToggleMeal={handleMealToggle}
                        onRetry={refresh}
                    />
                    <DietAdherence
                        adherence={data.adherence}
                        error={data.adherenceError}
                        loading={loading}
                        disabled={saving}
                        onRetry={refresh}
                    />
                </>
            )}
            {!hasActiveDiet && loading && <p role="status" className="text-sm text-slate-400">Carregando dieta…</p>}
            {!hasActiveDiet && !loading && data.dietError && (
                <div className="section-panel flex flex-wrap items-center gap-3 text-sm">
                    <p role="alert" className="text-red-400">{data.dietError}</p>
                    <button type="button" onClick={refresh} disabled={saving} className="text-accent underline disabled:opacity-50">
                        Tentar novamente
                    </button>
                </div>
            )}
            {!hasActiveDiet && !loading && !data.dietError && <MealSuggestions />}
            <ImportDiet onImport={handleImport} disabled={loading || saving} hasActiveDiet={hasActiveDiet} />
        </div>
    );
}
