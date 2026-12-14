import { Component } from 'react';

export default class PageErrorBoundary extends Component {
    state = { failed: false };

    static getDerivedStateFromError() {
        return { failed: true };
    }

    render() {
        if (this.state.failed) {
            return (
                <div className="page-content">
                    <section className="section-panel space-y-3">
                        <h1 role="alert" className="page-title">Não foi possível abrir esta página</h1>
                        <button type="button" onClick={() => window.location.reload()} className="button-primary">
                            Recarregar página
                        </button>
                    </section>
                </div>
            );
        }
        return this.props.children;
    }
}