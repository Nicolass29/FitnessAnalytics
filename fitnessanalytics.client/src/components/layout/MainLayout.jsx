
import Slidebar from '../layout/Slidebar';
import Header from '../layout/Header';

export default function MainLayout({ children }) {
    return (
        <div className="min-h-screen bg-slate-950">
            <Slidebar />

            <div className="min-w-0 flex-1 md:ml-64">
                <Header />

                <main>
                    {children}
                </main>
            </div>
        </div>
    );
}
