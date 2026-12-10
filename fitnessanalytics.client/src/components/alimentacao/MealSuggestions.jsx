import { useEffect, useState } from 'react';
import { useAuth } from '../../auth/useAuth';
import { getApiError } from '../../service/Api';
import { getProfile } from '../../service/profile';

const meals = [
    { name: 'Café da manhã', foods: 'Cuscuz com ovo mexido e uma fatia de mamão.', share: 25, minimum: 3 },
    { name: 'Lanche da manhã', foods: 'Banana com aveia.', share: 8, minimum: 5 },
    { name: 'Almoço', foods: 'Arroz, feijão, frango grelhado e salada de folhas com tomate.', share: 35, minimum: 3 },
    { name: 'Lanche da tarde', foods: 'Iogurte natural com fruta da estação.', share: 12, minimum: 4 },
    { name: 'Jantar', foods: 'Arroz com lentilhas, abóbora assada e omelete.', share: 30, minimum: 3 },
    { name: 'Ceia', foods: 'Leite ou iogurte natural com uma fruta.', share: 7, minimum: 6 },
];

// DRI de energia (2023), manutenção para adultos na categoria de atividade inativa.
function estimateDailyEnergy({ age, weightKg, heightM, sex }) {
    if (age == null || age < 19 || !weightKg || !heightM) return null;
    const cm = heightM * 100;
    if (sex === 'male') return 753.07 - 10.83 * age + 6.50 * cm + 14.10 * weightKg;
    if (sex === 'female') return 584.90 - 7.01 * age + 5.72 * cm + 11.71 * weightKg;
    return null;
}

export default function MealSuggestions() {
    const { user } = useAuth();
    const preference = 'ritmado.mealsPerDay.' + user.id;
    const [count, setCount] = useState(() => {
        try {
            const saved = Number(localStorage.getItem(preference));
            if ([3, 4, 5, 6].includes(saved)) return saved;
        } catch { /* A preferência também funciona sem armazenamento local. */ }
        return 4;
    });
    const [profile, setProfile] = useState(null);
    const [error, setError] = useState('');
    const [attempt, setAttempt] = useState(0);
    useEffect(() => {
        const controller = new AbortController();
        getProfile(controller.signal).then(setProfile).catch((failure) => {
            if (!controller.signal.aborted) setError(getApiError(failure, 'Não foi possível carregar suas medidas.'));
        });
        return () => controller.abort();
    }, [attempt]);

    function chooseCount(value) {
        setCount(value);
        try { localStorage.setItem(preference, String(value)); } catch { /* Opcional. */ }
    }

    const selected = meals.filter(meal => count >= meal.minimum);
    const totalShare = selected.reduce((total, meal) => total + meal.share, 0);
    const energy = profile && estimateDailyEnergy(profile);
    return (
        <section className="section-panel space-y-5" aria-labelledby="suggestions-title">
            <div className="flex flex-wrap items-end justify-between gap-4">
                <div>
                    <h2 id="suggestions-title" className="text-xl font-semibold">Sugestões para o seu dia</h2>
                    <p className="mt-1 text-sm text-slate-400">Escolha quantas refeições cabem na sua rotina.</p>
                </div>
                <label className="flex items-center gap-3 text-sm font-medium">
                    Refeições por dia
                    <select value={count} onChange={event => chooseCount(Number(event.target.value))}
                        className="min-h-11 rounded-lg border border-slate-700 bg-slate-950 px-3 text-white">
                        {[3, 4, 5, 6].map(n => <option key={n}>{n}</option>)}
                    </select>
                </label>
            </div>
            {error && <p role="alert">{error}{' '}
                <button className="text-accent underline" onClick={() => { setError(''); setAttempt(attempt + 1); }}>Tentar novamente</button>
            </p>}
            {energy > 0 && <p className="text-sm text-slate-300">
                Com {profile.weightKg.toLocaleString('pt-BR')} kg e {profile.heightM.toLocaleString('pt-BR')} m, a referência
                de manutenção é de cerca de <strong>{(Math.round(energy / 10) * 10).toLocaleString('pt-BR')} kcal/dia</strong> para
                uma rotina sedentária. A estimativa considera sua idade e sexo e se aplica a adultos fora da gestação e da amamentação.
            </p>}
            <ol className="grid gap-3 sm:grid-cols-2" aria-live="polite">
                {selected.map(meal => (
                    <li key={meal.name} className="rounded-xl border border-slate-700 p-4">
                        <h3 className="font-semibold">{meal.name}</h3>
                        <p className="mt-1 text-sm text-slate-300">{meal.foods}</p>
                        {energy > 0 && <p className="mt-2 text-xs text-accent">Referência para a refeição ·
                            {' '}{Math.round(energy * meal.share / totalShare / 10) * 10} kcal</p>}
                    </li>
                ))}
            </ol>
            <p className="text-xs text-slate-400">As calorias de cada prato variam conforme as porções e o preparo.{' '}
                <a className="underline" href="https://www.gov.br/saude/pt-br/composicao/saps/ecv/publicacoes/guia-alimentar-para-populacao-brasileira">Guia Alimentar</a>
                {' · '}<a className="underline" href="https://www.canada.ca/en/health-canada/services/food-nutrition/healthy-eating/dietary-reference-intakes/tables/equations-estimate-energy-requirement.html">Cálculo da estimativa</a>
            </p>
        </section>
    );
}
