import { useCallback, useEffect, useRef, useState } from "react";
import { ApiError } from "../api/client";
import {
  listarPedidos,
  criarPedido,
  avancarStatusPedido,
  removerPedido,
  conectarPedidos,
} from "../services/pedidosService";
import type { Pedido, ItemPedido, OrigemPedido } from "../types/pedido";

export function usePedidos() {
  const [pedidos, setPedidos] = useState<Pedido[]>([]);
  const [salvando, setSalvando] = useState(false);
  const [avancando, setAvancando] = useState<ReadonlySet<string>>(new Set());
  const chaveDoEnvio = useRef<string | null>(null);

  const carregar = useCallback(async () => {
    try {
      setPedidos(await listarPedidos());
    } catch (erro) {
      console.error("Falha ao carregar os pedidos:", erro);
    }
  }, []);

  useEffect(() => {
    carregar();
    const conexao = conectarPedidos(carregar);
    return () => {
      conexao.stop();
    };
  }, [carregar]);

  async function criar(
    mesa: string,
    itens: ItemPedido[],
    origem: OrigemPedido = "salao",
    observacao?: string,
  ) {
    chaveDoEnvio.current ??= crypto.randomUUID();
    setSalvando(true);
    try {
      await criarPedido(mesa, origem, observacao?.trim() || undefined, itens, chaveDoEnvio.current);
      chaveDoEnvio.current = null;
      await carregar();
    } finally {
      setSalvando(false);
    }
  }

  async function avancarStatus(pedido: Pedido) {
    const id = pedido.id;
    if (!id || avancando.has(id)) return;

    setAvancando((atual) => new Set(atual).add(id));
    try {
      await avancarStatusPedido(id, pedido.status);
    } catch (erro) {
      if (!(erro instanceof ApiError && erro.status === 409)) throw erro;
    } finally {
      setAvancando((atual) => {
        const proximo = new Set(atual);
        proximo.delete(id);
        return proximo;
      });
      await carregar();
    }
  }

  async function remover(pedido: Pedido) {
    if (!pedido.id) return;
    setSalvando(true);
    try {
      await removerPedido(pedido.id);
      await carregar();
    } finally {
      setSalvando(false);
    }
  }

  return { pedidos, salvando, avancando, avancarStatus, criar, remover };
}
