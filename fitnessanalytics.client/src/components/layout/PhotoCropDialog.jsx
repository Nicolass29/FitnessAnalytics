import { useEffect, useRef, useState } from 'react';
import { getApiError } from '../../service/Api';

const size = 512;

function drawCrop(canvas, image, zoom, horizontal, vertical) {
    const crop = Math.min(image.width, image.height) / zoom;
    const x = (image.width - crop) * (horizontal + 100) / 200;
    const y = (image.height - crop) * (vertical + 100) / 200;
    const context = canvas.getContext('2d');
    context.clearRect(0, 0, size, size);
    context.drawImage(image, x, y, crop, crop, 0, 0, size, size);
}

export default function PhotoCropDialog({ file, onCancel, onSave }) {
    const dialog = useRef(null);
    const canvas = useRef(null);
    const [image, setImage] = useState(null);
    const [zoom, setZoom] = useState(1);
    const [horizontal, setHorizontal] = useState(0);
    const [vertical, setVertical] = useState(0);
    const [error, setError] = useState('');
    const [saving, setSaving] = useState(false);

    useEffect(() => {
        const element = dialog.current;
        element.showModal();
        return () => element.close();
    }, []);

    useEffect(() => {
        let disposed = false;
        let bitmap;
        createImageBitmap(file).then((decoded) => {
            if (disposed) decoded.close();
            else {
                bitmap = decoded;
                setImage(decoded);
            }
        }).catch(() => {
            if (!disposed) setError('Não foi possível abrir a foto.');
        });
        return () => {
            disposed = true;
            bitmap?.close();
        };
    }, [file]);

    useEffect(() => {
        if (image) drawCrop(canvas.current, image, zoom, horizontal, vertical);
    }, [image, zoom, horizontal, vertical]);

    async function handleSave(event) {
        event.preventDefault();
        if (!image || saving) return;
        setSaving(true);
        setError('');
        try {
            const type = /\.png$/i.test(file.name) ? 'image/png' : 'image/jpeg';
            drawCrop(canvas.current, image, zoom, horizontal, vertical);
            const cropped = await new Promise((resolve) => canvas.current.toBlob(resolve, type, 0.92));
            if (!cropped) throw new Error('Não foi possível preparar o recorte.');
            await onSave(cropped);
        } catch (failure) {
            setError(getApiError(failure, 'Não foi possível salvar a foto.'));
            setSaving(false);
        }
    }

    return (
        <dialog ref={dialog} aria-labelledby="photo-crop-title"
            onCancel={(event) => { event.preventDefault(); if (!saving) onCancel(); }}
            className="fixed inset-0 m-auto max-h-[95dvh] w-[calc(100%-2rem)] max-w-md overflow-auto rounded-2xl border border-slate-700 bg-slate-900 p-5 text-white shadow-xl backdrop:bg-black/70">
            <form className="space-y-4" onSubmit={handleSave}>
                <h2 id="photo-crop-title" className="text-xl font-bold">Ajustar foto do perfil</h2>
                <canvas ref={canvas} width={size} height={size}
                    className="mx-auto aspect-square w-full max-w-56 rounded-full bg-slate-800"
                    aria-label="Prévia do recorte da foto" />
                {!image && !error && <p role="status" className="text-sm text-slate-400">Carregando foto…</p>}
                {error && <p role="alert" className="text-sm text-rose-400">{error}</p>}
                <fieldset disabled={!image || saving} className="space-y-2">
                    <label className="block text-sm">Zoom
                        <input className="block w-full accent-accent" type="range" min="1" max="3" step="0.01"
                            value={zoom} onChange={(event) => setZoom(Number(event.target.value))} />
                    </label>
                    <label className="block text-sm">Posição horizontal
                        <input className="block w-full accent-accent" type="range" min="-100" max="100"
                            value={horizontal} onChange={(event) => setHorizontal(Number(event.target.value))} />
                    </label>
                    <label className="block text-sm">Posição vertical
                        <input className="block w-full accent-accent" type="range" min="-100" max="100"
                            value={vertical} onChange={(event) => setVertical(Number(event.target.value))} />
                    </label>
                </fieldset>
                <div className="flex justify-end gap-3">
                    <button type="button" disabled={saving} onClick={onCancel} className="rounded-lg border border-slate-700 px-4 py-2 text-sm">Cancelar</button>
                    <button type="submit" disabled={!image || saving} className="rounded-lg bg-accent-fill px-4 py-2 text-sm font-semibold text-on-accent disabled:opacity-60">
                        {saving ? 'Salvando…' : 'Salvar foto'}
                    </button>
                </div>
            </form>
        </dialog>
    );
}
