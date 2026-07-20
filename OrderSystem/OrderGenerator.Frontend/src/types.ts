export interface OrderRequest {
  symbol: string;
  side: 'Buy' | 'Sell';
  quantity: number;
  price: number;
}

export interface OrderResponse {
  clOrdID: string;
  status: 'Accepted' | 'Rejected' | 'Timeout' | 'Error';
  message: string;
  symbol?: string;
  side?: string;
  quantity?: number;
  price?: number;
  timestamp: string;
}

export interface ConnectionStatus {
  fixSessionLoggedOn: boolean;
  timestamp: string;
}
