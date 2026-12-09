import { Navigate } from "react-router-dom";
import { useAuth } from "../context/useAuth";

export default function RotaProtegida({ children }: { children: React.ReactNode }) {
  const { usuario, carregando } = useAuth();

  if (carregando) {
    return (
      <div className="flex h-dvh items-center justify-center bg-papel text-tinta-suave">
        Carregando…
      </div>
    );
  }

  if (!usuario) {
    return <Navigate to="/" replace />;
  }

  return <>{children}</>;
}
