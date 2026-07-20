import { OrderRequest, OrderResponse, ConnectionStatus } from './types';

const API_BASE_URL = 'http://localhost:5100/api';

export async function submitOrder(order: OrderRequest): Promise<OrderResponse> {
  const response = await fetch(`${API_BASE_URL}/orders`, {
    method: 'POST',
    headers: {
      'Content-Type': 'application/json',
    },
    body: JSON.stringify(order),
  });

  if (!response.ok) {
    const errorData = await response.json().catch(() => ({}));
    throw new Error(errorData.error || errorData.title || `HTTP Error ${response.status}`);
  }

  return response.json();
}

export async function checkConnectionStatus(): Promise<ConnectionStatus> {
  const response = await fetch(`${API_BASE_URL}/orders/status`);
  if (!response.ok) {
    throw new Error(`Failed to check status: ${response.status}`);
  }
  return response.json();
}
