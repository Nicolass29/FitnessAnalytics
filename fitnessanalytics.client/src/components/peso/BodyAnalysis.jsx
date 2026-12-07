import { Activity, Scale, Percent, Dumbbell, Ruler, Flame, AlertTriangle, CheckCircle2 } from 'lucide-react';
import { Link } from 'react-router-dom';
import { formatEvaluationDate, formatMeasurement } from './format';

const statuses = {
    warning: 'bg-amber-500/10 text-amber-300 border-amber-500/20',
    success: 'bg-emerald-500/10 text-emerald-300 border-emerald-500/20',
    neutral: 'bg-slate-800 text-slate-300 border-slate-700'
};

const sexLabels = { male: 'Masculino', female: 'Feminino', other: 'Outro' };
const profileFields = { birthDate: 'data de nascimento', sex: 'sexo', heightM: 'altura' };

function IndicatorCard({ title, indicator, unit, icon: Icon, leading }) {
    const classification = indicator?.isEstimated ? 'Estimativa' : indicator?.classification;

    return (
        <div className={`rounded-xl border border-slate-800 bg-slate-900 p-4 ${leading ? 'mb-5' : ''}`}>
            <div className="mb-4 flex items-center justify-between gap-2">
                <span className="rounded-lg bg-slate-800 p-2 text-slate-300"><Icon size={20} /></span>
                {classification && (
                    <span className={`rounded-full border px-2.5 py-1 text-xs font-medium ${statuses[indicator.status] || statuses.neutral}`}>
                        {classification}
                    </span>
                )}
            </div>
            <p className="text-sm text-slate-400">{title}</p>
            <p className="mt-1 text-2xl font-bold text-white">{formatMeasurement(indicator?.value, unit)}</p>
            <p className="mt-3 text-xs leading-relaxed text-slate-400">{indicator?.description || 'Nenhum valor disponível'}</p>
            {indicator?.date && <p className="mt-2 text-xs text-slate-400">{formatEvaluationDate(indicator.date)}</p>}
        </div>
    );
}

export default function BodyAnalysis({ analysis }) {
    const { profile, evaluationDate, bmi, bodyFat, muscleMass, waist, basalMetabolism, insights, missingProfileFields } = analysis;

    return (
        <section className="mt-8">
            <div className="mb-5 flex flex-wrap items-center justify-between gap-3">
                <div className="flex items-center gap-2">
                    <Activity size={21} className="text-emerald-400" />
                    <h2 className="text-xl font-bold text-white">Análise corporal</h2>
                </div>
                {evaluationDate && (
                    <p className="text-sm text-slate-400">Última avaliação em {formatEvaluationDate(evaluationDate)}</p>
                )}
            </div>
            <dl className="mb-4 flex flex-wrap gap-x-6 gap-y-3 rounded-xl border border-slate-800 bg-slate-900 p-4">
                <div>
                    <dt className="text-xs text-slate-400">Idade</dt>
                    <dd className="mt-1 text-sm font-medium text-white">{formatMeasurement(profile.age, 'anos')}</dd>
                </div>
                <div>
                    <dt className="text-xs text-slate-400">Sexo</dt>
                    <dd className="mt-1 text-sm font-medium text-white">{sexLabels[profile.sex] || '—'}</dd>
                </div>
                <div>
                    <dt className="text-xs text-slate-400">Altura</dt>
                    <dd className="mt-1 text-sm font-medium text-white">{formatMeasurement(profile.heightM, 'm')}</dd>
                </div>
            </dl>
            {missingProfileFields.length > 0 && (
                <p className="mb-5 text-sm text-slate-400">
                    Complete seu perfil para a análise. Campos pendentes: {missingProfileFields.map(field => profileFields[field]).filter(Boolean).join(', ')}.{' '}
                    <Link to="/perfil" className="font-medium text-emerald-400 underline">Editar perfil</Link>
                </p>
            )}
            {evaluationDate ? (
                <>
                    <IndicatorCard title="Índice de Massa Corporal (IMC)" indicator={bmi} icon={Scale} leading />
                    <div className="mb-5 grid grid-cols-1 gap-4 sm:grid-cols-2 xl:grid-cols-4">
                        <IndicatorCard title="Gordura corporal" indicator={bodyFat} unit="%" icon={Percent} />
                        <IndicatorCard title="Massa muscular" indicator={muscleMass} unit="kg" icon={Dumbbell} />
                        <IndicatorCard title="Circunferência abdominal" indicator={waist} unit="cm" icon={Ruler} />
                        <IndicatorCard title="Metabolismo basal" indicator={basalMetabolism} unit="kcal/dia" icon={Flame} />
                    </div>
                    {insights.length > 0 && (
                        <div className="rounded-xl border border-slate-800 bg-slate-900 p-5">
                            <h3 className="mb-4 font-semibold text-white">Interpretação dos indicadores</h3>
                            <div className="space-y-4">
                                {insights.map(({ status, title, message }) => (
                                    <div key={title} className="flex items-start gap-3">
                                        {status === 'warning' ? (
                                            <AlertTriangle size={18} className="mt-0.5 shrink-0 text-amber-400" />
                                        ) : (
                                            <CheckCircle2 size={18} className="mt-0.5 shrink-0 text-emerald-400" />
                                        )}
                                        <div>
                                            <p className="text-sm font-medium text-white">{title}</p>
                                            <p className="mt-1 text-sm text-slate-400">{message}</p>
                                        </div>
                                    </div>
                                ))}
                            </div>
                        </div>
                    )}
                </>
            ) : (
                <p className="rounded-xl border border-slate-800 bg-slate-900 p-5 text-sm text-slate-400">
                    Registre uma avaliação para visualizar a análise corporal.
                </p>
            )}
        </section>
    );
}
