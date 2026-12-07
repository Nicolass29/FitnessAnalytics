export default function PageHeading({ title, description }) {
    return (
        <header className="space-y-2">
            <h1 className="text-3xl font-semibold tracking-tight sm:text-4xl">{title}</h1>
            <p className="max-w-prose text-base text-slate-400">{description}</p>
        </header>
    );
}
