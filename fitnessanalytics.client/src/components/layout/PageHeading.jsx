export default function PageHeading({ title, description, actions }) {
    return (
        <header className="page-heading">
            <div className="min-w-0 space-y-2">
                <h1 className="page-title">{title}</h1>
                {description && <p className="max-w-prose text-pretty text-base text-slate-400">{description}</p>}
            </div>
            {actions}
        </header>
    );
}
