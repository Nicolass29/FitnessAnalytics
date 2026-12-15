const templates = {
    evaluations: {
        name: 'Avaliações',
        filename: 'Modelo_Avaliacoes.pdf',
        pages: [{
            title: 'Peso e medidas',
            hint: 'Preencha a data (DD/MM/AAAA) e o peso. Idade e demais medidas são opcionais.',
            headers: ['Data', 'Peso (kg)', 'Gordura corporal (%)', 'Massa muscular (kg)', 'Cintura (cm)', 'IMC', 'Metabolismo basal (kcal)', 'Idade (anos)'],
            widths: [100, 72, 105, 110, 92, 55, 145, 85],
            rows: 12,
        }],
    },
    diet: {
        name: 'Dieta',
        filename: 'Modelo_Dieta.pdf',
        pages: [{
            title: 'Metas da dieta',
            hint: 'Informe o objetivo e as calorias diárias. A meta de proteína é opcional.',
            headers: ['Campo', 'Valor'],
            widths: [225, 455],
            rowLabels: ['Objetivo', 'Calorias diárias (kcal)', 'Meta de proteína (g)'],
        }, {
            title: 'Refeições e alimentos',
            hint: 'Use uma linha por alimento. Repita o nome e o horário (HH:MM) da refeição quando necessário.',
            headers: ['Refeição', 'Horário', 'Alimento'],
            widths: [180, 100, 400],
            rows: 16,
        }],
    },
    workouts: {
        name: 'Treinos',
        filename: 'Modelo_Importacao_Treinos.pdf',
        pages: [{
            title: 'Ficha de treinos',
            hint: 'Dê um nome a cada treino. Use esse mesmo nome na página de exercícios.',
            headers: ['Nome do treino', 'Foco'],
            widths: [230, 450],
            rows: 10,
        }, {
            title: 'Exercícios',
            hint: 'Use Strength para musculação ou Cardio para cardio. Preencha apenas as metas do tipo escolhido.',
            headers: ['Treino', 'Exercício', 'Tipo', 'Séries', 'Repetições', 'Descanso (segundos)', 'Duração (minutos)', 'Distância (km)', 'Velocidade (km/h)', 'Inclinação (%)', 'Ordem'],
            widths: [125, 190, 85, 55, 77, 108, 103, 85, 103, 88, 60],
            rows: 16,
        }],
    },
};

export async function buildPdfTemplate(kind) {
    const { PDFDocument, StandardFonts, rgb } = await import('pdf-lib');
    const template = templates[kind];
    const document = await PDFDocument.create();
    document.setTitle(`Ritmado - ${template.name}`);
    document.setLanguage('pt-BR');

    const font = await document.embedFont(StandardFonts.Helvetica);
    const bold = await document.embedFont(StandardFonts.HelveticaBold);
    const form = document.getForm();
    const ink = rgb(0.07, 0.13, 0.2);
    const accent = rgb(0, 0.37, 0.33);
    const muted = rgb(0.27, 0.32, 0.38);
    const background = rgb(0.95, 0.98, 0.98);
    const border = rgb(0.73, 0.81, 0.82);

    template.pages.forEach(({ title, hint, headers, widths, rows, rowLabels }, tableIndex) => {
        const width = widths.reduce((total, value) => total + value, 0);
        const margin = 32;
        const height = 605;
        const page = document.addPage([width + margin * 2, height]);
        const text = (value, x, y, size, typeface = font, color = ink) =>
            page.drawText(value, { x, y, size, font: typeface, color });

        text('Ritmado', margin, 565, 13, bold, accent);
        text(title, margin, 531, 24, bold);
        text(hint, margin, 506, 11, font, muted);
        text('Preencha os campos, salve o PDF com as alterações e envie o arquivo no Ritmado.', margin, 487, 10, font, muted);

        page.drawRectangle({ x: margin, y: 441, width, height: 26, color: accent });
        let nextX = margin;
        const starts = headers.map((header, column) => {
            const x = nextX;
            text(header, x + 7, 450, 9, bold, rgb(1, 1, 1));
            nextX += widths[column];
            return x;
        });

        for (let row = 0; row < (rowLabels?.length ?? rows); row++) {
            const y = 417 - row * 23;
            starts.forEach((x, column) => {
                if (rowLabels && column === 0) {
                    text(rowLabels[row], x + 7, y + 6, 10);
                    return;
                }

                const field = form.createTextField(`ritmado_${kind}_${tableIndex}_${row + 2}_${column + 1}`);
                field.addToPage(page, {
                    x: x + 2, y, width: widths[column] - 4, height: 20,
                    font, textColor: ink, borderColor: border, borderWidth: 0.6, backgroundColor: background,
                });
                field.setFontSize(10);
            });
        }
    });

    return document.save();
}

export async function downloadPdfTemplate(kind) {
    const bytes = await buildPdfTemplate(kind);
    const url = URL.createObjectURL(new Blob([bytes], { type: 'application/pdf' }));
    const link = document.createElement('a');
    link.href = url;
    link.download = templates[kind].filename;
    document.body.append(link);
    link.click();
    link.remove();
    setTimeout(() => URL.revokeObjectURL(url), 1000);
}
