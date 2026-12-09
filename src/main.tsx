import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { BrowserRouter, Routes, Route } from 'react-router-dom'
import './index.css'
import { AuthProvider } from './context/AuthContext.tsx'
import RotaProtegida from './components/RotaProtegida.tsx'
import RotaAdmin from './components/RotaAdmin.tsx'
import Layout from './components/Layout.tsx'
import Login from './pages/Login.tsx'
import Cardapio from './pages/Cardapio.tsx'
import Estoque from './pages/Estoque.tsx'
import Pedidos from './pages/Pedidos.tsx'
import Financeiro from './pages/Financeiro.tsx'
import Historico from './pages/Historico.tsx'
import Logs from './pages/Logs.tsx'
import Usuarios from './pages/Usuarios.tsx'
import Cozinha from './pages/Cozinha.tsx'
import Gastos from './pages/Gastos.tsx'
import { temaSalvo } from './hooks/useTheme.ts'

document.documentElement.classList.toggle('dark', temaSalvo() === 'dark')

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <AuthProvider>
      <BrowserRouter>
        <Routes>
          <Route path="/" element={<Login />} />

          <Route
            path="/cozinha"
            element={
              <RotaProtegida>
                <Cozinha />
              </RotaProtegida>
            }
          />

          <Route
            element={
              <RotaProtegida>
                <Layout />
              </RotaProtegida>
            }
          >
            <Route path="/cardapio" element={<Cardapio />} />
            <Route path="/estoque" element={<Estoque />} />
            <Route path="/pedidos" element={<Pedidos />} />
            <Route path="/gastos" element={<Gastos />} />
            <Route path="/financeiro" element={<RotaAdmin><Financeiro /></RotaAdmin>} />
            <Route path="/historico" element={<Historico />} />
            <Route path="/logs" element={<RotaAdmin><Logs /></RotaAdmin>} />
            <Route path="/usuarios" element={<RotaAdmin><Usuarios /></RotaAdmin>} />
          </Route>
        </Routes>
      </BrowserRouter>
    </AuthProvider>
  </StrictMode>,
)