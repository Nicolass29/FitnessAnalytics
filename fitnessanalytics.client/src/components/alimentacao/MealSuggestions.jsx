import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { useAuth } from '../../auth/useAuth';
import { getApiError } from '../../service/Api';
import { fitnessGoals } from '../../service/fitnessGoals';
import { getProfile } from '../../service/profile';

const meals = [
    { name: 'Café da manhã', foods: 'Cuscuz com ovo mexido e uma fatia de mamão.', share: 25, minimum: 3 },
    { name: 'Lanche da manhã', foods: 'Banana com aveia.', share: 8, minimum: 5 },
    { name: 'Almoço', foods: 'Arroz, feijão, frango grelhado e salada de folhas com tomate.', share: 35, minimum: 3 },
    { name: 'Lanche da tarde', foods: 'Iogurte natural com fruta da estação.', share: 12, minimum: 4 },
    { name: 'Jantar', foods: 'Arroz com lentilhas, abóbora assada e omelete.', share: 30, minimum: 3 },
    { name: 'Ceia', foods: 'Leite ou iogurte natural com uma fruta.', share: 7, minimum: 6 },
];

// DRI de energia (2023) para adultos na categoria de atividade inativa.
const coefficients = {
    male: { base: 753.07, age: 10.83, height: 6.50, weight: 14.10 },
    female: { base: 584.90, age: 7.01, height: 5.72, weight: 11.71 },
};
const formatNumber = new Intl.NumberFormat('pt-BR').format;
const roundedEnergy = value => formatNumber(Math.round(value / 10) * 10);

function EnergyExplanation({ profile, energy, terms }) {
    const heightCm = Math.round(profile.heightM * 100);
    return (
        <details className="rounded-xl border border-slate-700 p-4 text-sm text-slate-300">
            <summary className="cursor-pointer font-semibold text-accent">Como calculamos a estimativa?</summary>
            <div className="mt-3 space-y-3">
                <p>Usamos as equações de referência de energia (DRI 2023) para estimar quantas calorias
                    um adulto com pouca atividade física gasta por dia. A conta usa sua idade em anos,
                    altura em centímetros e peso em quilos. Os coeficientes variam conforme o sexo informado.</p>
                {energy > 0 ? (
                    <p className="rounded-lg bg-slate-950 p-3 tabular-nums">
                        {formatNumber(terms.base)} − ({formatNumber(terms.age)} × {profile.age} anos) +{' '}
                        ({formatNumber(terms.height)} × {heightCm} cm) +{' '}
                        ({formatNumber(terms.weight)} × {formatNumber(profile.weightKg)} kg)
                        {' ≈ '}{roundedEnergy(energy)} kcal/dia
                    </p>
                ) : (
                    <p>O cálculo nesta tela está disponível a partir de 19 anos, com peso, altura
                        e sexo feminino ou masculino informados. Os exemplos de refeições continuam disponíveis.</p>
                )}
                <p>Ao mudar o número de refeições, redistribuímos o total diário. Almoço e jantar
                    recebem uma parte maior, e arredondamos a referência de cada refeição para a dezena de kcal.
                    As calorias dos pratos variam conforme as porções e o preparo.</p>
                <p>A referência é de manutenção de peso e se aplica a adultos fora da gestação e da amamentação.</p>
                <a className="text-accent underline" href="https://www.canada.ca/en/health-canada/services/food-nutrition/healthy-eating/dietary-reference-intakes/tables/equations-estimate-energy-requirement.html"
                    target="_blank" rel="noopener noreferrer">
                    Tabela das equações de energia<span className="sr-only"> (abre em nova aba)</span>
                </a>
            </div>
        </details>
    );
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
    const terms = coefficients[profile?.sex];
    const energy = terms && profile.age >= 19 && profile.weightKg > 0 && profile.heightM > 0
        ? terms.base - terms.age * profile.age + terms.height * Math.round(profile.heightM * 100) + terms.weight * profile.weightKg
        : null;
    const goal = fitnessGoals[profile?.fitnessGoal];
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
            {profile && (
                <div className="space-y-3">
                    {goal && <div className="space-y-1">
                        <h3 className="font-semibold">{goal.label}</h3>
                        <p className="text-sm text-slate-300">{goal.suggestion}</p>
                    </div>}
                    <Link className="text-sm text-accent underline" to="/perfil">{goal ? 'Editar objetivo' : 'Definir objetivo no perfil'}</Link>
                    {energy > 0 && <p className="text-sm text-slate-300">
                        Estimativa de manutenção para uma rotina sedentária · <strong>{roundedEnergy(energy)} kcal/dia</strong>
                    </p>}
                    <EnergyExplanation profile={profile} energy={energy} terms={terms} />
                </div>
            )}
            <ol className="grid gap-3 sm:grid-cols-2" aria-live="polite">
                {selected.map(meal => (
                    <li key={meal.name} className="rounded-xl border border-slate-700 p-4">
                        <h3 className="font-semibold">{meal.name}</h3>
                        <p className="mt-1 text-sm text-slate-300">{meal.foods}</p>
                        {energy > 0 && <p className="mt-2 text-xs text-accent">Referência para a refeição ·
                            {' '}{roundedEnergy(energy * meal.share / totalShare)} kcal</p>}
                    </li>
                ))}
            </ol>
            <details className="rounded-xl border border-slate-700 p-4 text-sm text-slate-300">
                <summary className="cursor-pointer font-semibold text-accent">Mais ideias para o lanche</summary>
                <ul className="mt-3 space-y-2">
                    <li>Banana-prata (80 g) com aveia em flocos finos (15 g) · cerca de <strong>143 kcal</strong></li>
                    <li>Vitamina de leite integral, banana, mamão, maçã e aveia (240 mL) · cerca de <strong>198 kcal</strong></li>
                    <li>Panqueca de banana e aveia (80 g) · cerca de <strong>259 kcal</strong></li>
                </ul>
                <p className="mt-3 text-xs text-slate-400">Valores por porção da{' '}
                    <a className="underline" href="https://www.tbca.net.br/" target="_blank" rel="noopener noreferrer">
                        Tabela Brasileira de Composição de Alimentos (TBCA)<span className="sr-only"> (abre em nova aba)</span>
                    </a>. Consulte também a{' '}
                    <a className="underline" href="https://nepa.unicamp.br/wp-content/uploads/sites/27/2023/10/taco_4_edicao_ampliada_e_revisada.pdf"
                        target="_blank" rel="noopener noreferrer">
                        TACO (Unicamp)<span className="sr-only"> (abre em nova aba)</span>
                    </a>.
                </p>
            </details>
            <a className="text-sm text-accent underline" href="https://www.gov.br/saude/pt-br/composicao/saps/ecv/publicacoes/guia-alimentar-para-populacao-brasileira"
                target="_blank" rel="noopener noreferrer">Guia Alimentar<span className="sr-only"> (abre em nova aba)</span></a>
        </section>
    );
}
