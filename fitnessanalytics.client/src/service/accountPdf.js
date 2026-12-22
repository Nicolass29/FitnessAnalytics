import { strFromU8, unzipSync } from 'fflate';
import { downloadFile } from './Api';
import { formatEvaluationDate } from '../components/peso/format';

const pageWidth = 595.28;
const pageHeight = 841.89;
const margin = 48;
const number = new Intl.NumberFormat('pt-BR', { maximumFractionDigits: 3 });
const instant = new Intl.DateTimeFormat('pt-BR', { dateStyle: 'short', timeStyle: 'short', timeZone: 'America/Sao_Paulo' });
const date = value => value ? formatEvaluationDate(value.slice(0, 10)) : null;
function timestamp(value) {
    if (!value) return null;
    const utc = typeof value === 'string' && !/(?:Z|[+-]\d{2}:\d{2})$/i.test(value) ? value + 'Z' : value;
    return instant.format(new Date(utc));
}
const quantity = (value, unit) => value == null ? null : number.format(value) + ' ' + unit;
const scopeName = { 1: 'Alimentação', 2: 'Treino' };
const sexName = { 1: 'Masculino', 2: 'Feminino', 3: 'Outro' };
const goalName = {
    'maintain-weight': 'Manter o peso', 'lose-weight': 'Perder peso', 'gain-weight': 'Ganhar peso',
    'reduce-body-fat': 'Reduzir gordura corporal', 'gain-muscle': 'Ganhar massa muscular'
};

function wrap(text, font, size, width) {
    const lines = [];
    let line = '';
    for (const word of text.split(/\s+/)) {
        const next = line ? line + ' ' + word : word;
        if (font.widthOfTextAtSize(next, size) <= width) {
            line = next;
            continue;
        }
        if (line) lines.push(line);
        line = '';
        for (const char of word) {
            if (font.widthOfTextAtSize(line + char, size) > width) {
                lines.push(line);
                line = char;
            } else {
                line += char;
            }
        }
    }
    if (line) lines.push(line);
    return lines;
}

function present(fields) {
    return fields.filter(([, value]) => value != null && value !== '')
        .map(([label, value]) => label + ': ' + value).join('  |  ');
}

function measurement(evaluation) {
    return [
        ['Peso', quantity(evaluation.weightKg, 'kg')], ['Idade na avaliação', quantity(evaluation.ageYears, 'anos')],
        ['Gordura corporal', quantity(evaluation.bodyFatPct, '%')], ['IMC', evaluation.bmi],
        ['Massa muscular', quantity(evaluation.muscleMassKg, 'kg')], ['Massa magra', quantity(evaluation.leanMassKg, 'kg')],
        ['Massa gorda', quantity(evaluation.fatMassKg, 'kg')], ['Metabolismo basal', quantity(evaluation.basalMetabolism, 'kcal/dia')],
        ['Biotipo', evaluation.bodyType]
    ];
}

function exerciseDetails(exercise) {
    return [
        ['Tipo', exercise.type === 'Cardio' ? 'Cardio' : 'Musculação'],
        ['Séries', exercise.targetSets], ['Repetições', exercise.targetReps],
        ['Descanso', quantity(exercise.restSeconds, 's')], ['Duração', quantity(exercise.targetDurationSeconds, 's')],
        ['Distância', quantity(exercise.targetDistanceKm, 'km')], ['Velocidade', quantity(exercise.targetSpeedKmh, 'km/h')],
        ['Inclinação', quantity(exercise.targetInclinePercent, '%')]
    ];
}

export async function buildAccountPdf(zipBytes, generatedAt = new Date()) {
    const { PDFDocument, StandardFonts, rgb } = await import('pdf-lib');
    const archive = unzipSync(zipBytes);
    const read = name => JSON.parse(strFromU8(archive[name]));
    const profile = read('perfil.json');
    const pdf = await PDFDocument.create();
    pdf.setTitle('Ritmado - Meus dados');
    pdf.setLanguage('pt-BR');
    pdf.setCreationDate(generatedAt);
    pdf.setModificationDate(generatedAt);
    const regular = await pdf.embedFont(StandardFonts.Helvetica);
    const bold = await pdf.embedFont(StandardFonts.HelveticaBold);
    const supported = new Set(regular.getCharacterSet());
    const ink = rgb(0.1, 0.16, 0.24);
    const muted = rgb(0.29, 0.35, 0.41);
    const accent = rgb(0.08, 0.38, 0.35);
    const rule = rgb(0.83, 0.89, 0.89);
    let page;
    let y;

    function safeText(value) {
        return Array.from(String(value).normalize('NFC'), char => {
            if (/\s/.test(char)) return ' ';
            return supported.has(char.codePointAt(0)) ? char : '?';
        }).join('');
    }

    function newPage() {
        page = pdf.addPage([pageWidth, pageHeight]);
        page.drawText('RITMADO  /  MEUS DADOS', { x: margin, y: pageHeight - 34, font: bold, size: 10, color: accent });
        page.drawLine({ start: { x: margin, y: pageHeight - 43 }, end: { x: pageWidth - margin, y: pageHeight - 43 }, color: rule });
        y = pageHeight - 70;
    }

    function space(height) {
        if (y - height < 54) newPage();
    }

    function paragraph(text, { size = 10.5, font = regular, color = ink, indent = 0 } = {}) {
        if (!text) return;
        const lineHeight = size * 1.42;
        for (const line of wrap(safeText(text), font, size, pageWidth - 2 * margin - indent)) {
            space(lineHeight);
            page.drawText(line, { x: margin + indent, y, size, font, color });
            y -= lineHeight;
        }
        y -= 3;
    }

    function section(title, data) {
        space(68);
        y -= 11;
        page.drawLine({ start: { x: margin, y: y + 7 }, end: { x: pageWidth - margin, y: y + 7 }, color: rule });
        y -= 9;
        paragraph(title, { size: 15, font: bold, color: accent });
        if (data?.length === 0) paragraph('Nenhum registro.', { color: muted });
    }

    function item(title, fields, indent = 0) {
        space(47);
        paragraph(title, { font: bold, indent });
        paragraph(present(fields), { indent });
    }

    newPage();
    paragraph('Cópia dos seus dados', { size: 25, font: bold });
    paragraph('Gerada em ' + timestamp(generatedAt), { color: muted });
    section('Perfil');
    item(profile.name || 'Conta Ritmado', [
        ['E-mail', profile.email], ['Contato', profile.contactEmail],
        ['Criada em', timestamp(profile.createdAt)], ['Maioridade confirmada em', timestamp(profile.adultConfirmedAt)],
        ['Objetivo', goalName[profile.fitnessGoal] ?? profile.fitnessGoal],
        ['Sexo', sexName[profile.sex]], ['Altura', quantity(profile.heightM, 'm')],
        ['Data de nascimento registrada anteriormente', date(profile.legacyBirthDate)]
    ]);

    const photo = archive['foto.png'] ? await pdf.embedPng(archive['foto.png']) :
        archive['foto.jpg'] ? await pdf.embedJpg(archive['foto.jpg']) : null;
    if (photo) {
        const dimensions = photo.scale(Math.min(72 / photo.width, 72 / photo.height, 1));
        space(dimensions.height + 12);
        page.drawImage(photo, { x: margin, y: y - dimensions.height, ...dimensions });
        y -= dimensions.height + 12;
    }

    if (archive['consentimento-corporal.json']) {
        const decisions = read('consentimento-corporal.json');
        section('Permissão para acompanhamento corporal', decisions);
        for (const decision of decisions) {
            item(decision.granted ? 'Autorizado' : 'Revogado', [
                ['Versão', decision.version], ['Data', timestamp(decision.recordedAt)]
            ]);
        }
    }

    const evaluations = read('avaliacoes.json');
    section('Avaliações corporais', evaluations);
    for (const entry of evaluations) {
        item(date(entry.date), measurement(entry));
        paragraph(present([
            ['Cabeça', entry.headCm], ['Pescoço', entry.neckCm], ['Ombros', entry.shoulderCm], ['Peito', entry.chestCm],
            ['Cintura', entry.waistCm], ['Quadril', entry.hipCm], ['Braço esquerdo', entry.leftArmCm], ['Braço direito', entry.rightArmCm],
            ['Coxa esquerda', entry.leftThighCm], ['Coxa direita', entry.rightThighCm],
            ['Panturrilha esquerda', entry.leftCalfCm], ['Panturrilha direita', entry.rightCalfCm]
        ].map(([label, value]) => [label, quantity(value, 'cm')])));
    }

    const diets = read('dietas.json');
    section('Alimentação', diets);
    for (const diet of diets) {
        item(diet.goal, [
            ['Calorias', quantity(diet.dailyCalories, 'kcal/dia')], ['Proteína', quantity(diet.proteinGoalG, 'g/dia')],
            ['Situação', diet.isActive ? 'Ativa' : 'Arquivada'], ['Arquivada em', timestamp(diet.archivedAt)]
        ]);
        for (const meal of diet.meals) {
            item(meal.name, [['Horário', meal.time?.slice(0, 5)], ['Alimentos', meal.foods.join(', ')]], 12);
            for (const log of meal.logs) paragraph('Refeição registrada em ' + date(log.date), { indent: 12, color: muted });
        }
    }

    const workouts = read('fichas-de-treino.json');
    section('Fichas de treino', workouts);
    for (const workout of workouts) {
        item(workout.name, [['Foco', workout.focus], ['Situação', workout.isActive ? 'Ativa' : 'Inativa']]);
        for (const exercise of workout.exercises) item(exercise.name, exerciseDetails(exercise), 12);
        for (const version of workout.versions) {
            item('Versão ' + version.versionNumber, [
                ['Registrada em', timestamp(version.createdAt)], ['Situação', version.isCurrent ? 'Atual' : 'Anterior']
            ], 12);
            for (const exercise of version.exercises) item(exercise.name, exerciseDetails(exercise), 24);
        }
    }

    const sessions = read('sessoes-de-treino.json');
    section('Sessões de treino', sessions);
    for (const session of sessions) {
        item(session.workout, [['Data', date(session.date)], ['Finalizada em', timestamp(session.finishedAt)]]);
        for (const set of session.sets) {
            item(set.name, [
                ['Série', set.setNumber], ['Carga', quantity(set.weightKg, 'kg')], ['Repetições', set.reps],
                ['Duração', quantity(set.durationSeconds, 's')], ['Distância', quantity(set.distanceKm, 'km')],
                ['Velocidade média', quantity(set.averageSpeedKmh, 'km/h')], ['Inclinação', quantity(set.inclinePercent, '%')]
            ], 12);
        }
    }

    const links = read('vinculos-profissionais.json');
    section('Vínculos profissionais', links);
    for (const link of links) {
        item(scopeName[link.scope] || 'Vínculo', [
            ['Tipo', link.isOwner ? 'Acesso à minha conta' : 'Acesso recebido'],
            ['Convite criado em', timestamp(link.createdAt)], ['Aceito em', timestamp(link.acceptedAt)],
            ['Revogado em', timestamp(link.revokedAt)]
        ]);
    }

    const activity = read('atividade-profissional.json');
    section('Atividade profissional', activity);
    for (const entry of activity) {
        item(scopeName[entry.scope] || 'Importação', [
            ['Data', timestamp(entry.createdAt)], ['Conta', entry.isOwner ? 'Minha conta' : 'Conta vinculada']
        ]);
    }

    const pages = pdf.getPages();
    pages.forEach((sheet, index) => {
        sheet.drawLine({ start: { x: margin, y: 42 }, end: { x: pageWidth - margin, y: 42 }, color: rule });
        const label = (index + 1) + ' / ' + pages.length;
        sheet.drawText(label, {
            x: pageWidth - margin - regular.widthOfTextAtSize(label, 9),
            y: 26, font: regular, size: 9, color: muted
        });
    });

    return pdf.save();
}

export async function downloadAccountPdf(zip) {
    const bytes = await buildAccountPdf(new Uint8Array(await zip.arrayBuffer()));
    downloadFile({ data: new Blob([bytes], { type: 'application/pdf' }), headers: {} }, 'ritmado-meus-dados.pdf');
}
