import React, { useState, useEffect } from 'react';
import { 
  Activity, 
  CheckCircle2, 
  XCircle, 
  Clock, 
  Coins, 
  ShieldAlert, 
  ArrowUpRight, 
  ArrowDownRight,
  RefreshCw,
  TrendingUp,
  TrendingDown
} from 'lucide-react';
import { submitOrder, checkConnectionStatus } from './api';
import { OrderRequest, OrderResponse } from './types';

export default function App() {
  // Form State
  const [symbol, setSymbol] = useState<string>('PETR4');
  const [side, setSide] = useState<'Buy' | 'Sell'>('Buy');
  const [quantity, setQuantity] = useState<string>('');
  const [price, setPrice] = useState<string>('');

  // UI State
  const [isLoading, setIsLoading] = useState<boolean>(false);
  const [isConnected, setIsConnected] = useState<boolean>(false);
  const [errorMsg, setErrorMsg] = useState<string | null>(null);
  
  // Blotter & Modal State
  const [blotter, setBlotter] = useState<OrderResponse[]>(() => {
    const saved = localStorage.getItem('trading_blotter');
    return saved ? JSON.parse(saved) : [];
  });
  const [activeModal, setActiveModal] = useState<OrderResponse | null>(null);

  // Sync Blotter to LocalStorage
  useEffect(() => {
    localStorage.setItem('trading_blotter', JSON.stringify(blotter));
  }, [blotter]);

  // Check FIX Connection status periodically
  useEffect(() => {
    async function checkHealth() {
      try {
        const status = await checkConnectionStatus();
        setIsConnected(status.fixSessionLoggedOn);
        setErrorMsg(null);
      } catch (err) {
        setIsConnected(false);
        setErrorMsg('Cannot connect to OrderGenerator backend API gateway.');
      }
    }
    
    checkHealth();
    const interval = setInterval(checkHealth, 3000);
    return () => clearInterval(interval);
  }, []);

  // Form Validation
  const validateForm = (): string | null => {
    const qtyNum = parseInt(quantity, 10);
    if (isNaN(qtyNum) || qtyNum <= 0) {
      return 'Quantity must be a positive integer.';
    }
    if (qtyNum >= 100000) {
      return 'Quantity must be less than 100,000.';
    }

    const priceNum = parseFloat(price);
    if (isNaN(priceNum) || priceNum <= 0) {
      return 'Price must be a positive decimal.';
    }
    if (priceNum >= 1000) {
      return 'Price must be less than R$1,000.00.';
    }

    // Multiple of 0.01 validation
    // Using decimal math check in JS to prevent floating point inaccuracy
    const priceCents = Math.round(priceNum * 100);
    const originalCents = priceNum * 100;
    if (Math.abs(priceCents - originalCents) > 0.001) {
      return 'Price must be a multiple of 0.01 (two decimal places).';
    }

    return null;
  };

  const handleOrderSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setErrorMsg(null);

    const validationError = validateForm();
    if (validationError) {
      setErrorMsg(validationError);
      return;
    }

    setIsLoading(true);

    const orderReq: OrderRequest = {
      symbol,
      side,
      quantity: parseInt(quantity, 10),
      price: parseFloat(price)
    };

    // Add temporary pending order to blotter for immediate feedback
    const tempClOrdId = 'PEND-' + Math.random().toString(36).substring(2, 9).toUpperCase();
    const pendingOrder: OrderResponse = {
      clOrdID: tempClOrdId,
      status: 'Timeout', // Overwritten on resolve
      message: 'Pending FIX match...',
      symbol: orderReq.symbol,
      side: orderReq.side,
      quantity: orderReq.quantity,
      price: orderReq.price,
      timestamp: new Date().toISOString()
    };

    // Add as pending status first
    setBlotter(prev => [pendingOrder, ...prev]);

    try {
      const response = await submitOrder(orderReq);
      
      // Update blotter: replace the pending item with the actual response
      setBlotter(prev => 
        prev.map(item => item.clOrdID === tempClOrdId ? response : item)
      );

      // Trigger modal overlay to show FIX ExecutionReport details
      setActiveModal(response);

      // Reset form fields
      setQuantity('');
      setPrice('');
    } catch (err: any) {
      const errorMsgText = err.message || 'Failed to submit order.';
      setErrorMsg(errorMsgText);

      // Mark the pending order as Error
      const failedOrder: OrderResponse = {
        ...pendingOrder,
        status: 'Error',
        message: errorMsgText
      };
      setBlotter(prev => 
        prev.map(item => item.clOrdID === tempClOrdId ? failedOrder : item)
      );
    } finally {
      setIsLoading(false);
    }
  };

  const clearBlotter = () => {
    if (confirm('Clear trading blotter history?')) {
      setBlotter([]);
    }
  };

  return (
    <div className="app-container">
      {/* Header Panel */}
      <header className="terminal-header">
        <div className="brand-section">
          <span className="brand-logo">⚡</span>
          <div>
            <h1 className="brand-title">QUANTUM CLEARING SYSTEMS</h1>
            <div className="brand-subtitle">FIX 4.4 Trading Desk</div>
          </div>
        </div>
        
        <div className="status-badge">
          <span className={`status-dot ${isConnected ? 'active' : 'inactive'}`}></span>
          <span>{isConnected ? 'FIX Session Connected' : 'FIX Session Offline'}</span>
        </div>
      </header>

      {/* Main Layout Grid */}
      <main className="dashboard-grid">
        
        {/* Left Column - Order Ticket */}
        <section className="glass-card">
          <h2 className="card-title">
            <Coins size={20} className="text-blue-400" />
            New Order Ticket
          </h2>

          {errorMsg && (
            <div style={{
              background: 'rgba(239, 68, 68, 0.1)',
              border: '1px solid rgba(239, 68, 68, 0.2)',
              borderRadius: '8px',
              padding: '0.75rem 1rem',
              color: '#fca5a5',
              fontSize: '0.9rem',
              marginBottom: '1.25rem',
              display: 'flex',
              alignItems: 'center',
              gap: '0.5rem'
            }}>
              <ShieldAlert size={18} />
              <span>{errorMsg}</span>
            </div>
          )}

          <form onSubmit={handleOrderSubmit}>
            
            {/* Symbol Dropdown */}
            <div className="form-group">
              <label className="form-label" htmlFor="symbol">Symbol / Asset</label>
              <select 
                id="symbol"
                className="select-input" 
                value={symbol} 
                onChange={(e) => setSymbol(e.target.value)}
                disabled={isLoading}
              >
                <option value="PETR4">PETR4 (Petrobras PN)</option>
                <option value="VALE3">VALE3 (Vale ON)</option>
                <option value="VIIA4">VIIA4 (Via Varejo PN)</option>
              </select>
            </div>

            {/* Side Toggle Buy/Sell */}
            <div className="form-group">
              <label className="form-label">Order Side</label>
              <div className="side-toggle-group">
                <button
                  type="button"
                  className={`side-btn buy ${side === 'Buy' ? 'selected' : ''}`}
                  onClick={() => setSide('Buy')}
                  disabled={isLoading}
                >
                  BUY
                </button>
                <button
                  type="button"
                  className={`side-btn sell ${side === 'Sell' ? 'selected' : ''}`}
                  onClick={() => setSide('Sell')}
                  disabled={isLoading}
                >
                  SELL
                </button>
              </div>
            </div>

            {/* Quantity Input */}
            <div className="form-group">
              <label className="form-label" htmlFor="quantity">Quantity (Shares)</label>
              <input
                id="quantity"
                type="number"
                className="text-input"
                placeholder="e.g. 500"
                value={quantity}
                onChange={(e) => setQuantity(e.target.value)}
                disabled={isLoading}
                min="1"
                max="99999"
              />
            </div>

            {/* Price Input */}
            <div className="form-group">
              <label className="form-label" htmlFor="price">Price (BRL)</label>
              <div style={{ position: 'relative' }}>
                <input
                  id="price"
                  type="number"
                  step="0.01"
                  className="text-input"
                  placeholder="e.g. 29.50"
                  value={price}
                  onChange={(e) => setPrice(e.target.value)}
                  disabled={isLoading}
                  min="0.01"
                  max="999.99"
                />
                <span style={{
                  position: 'absolute',
                  right: '1rem',
                  top: '50%',
                  transform: 'translateY(-50%)',
                  color: '#4b5563',
                  fontSize: '0.9rem',
                  fontWeight: 600
                }}>BRL</span>
              </div>
            </div>

            {/* Financial Risk Info */}
            <div className="limits-box">
              <div className="limit-item">
                <span>Value of Order:</span>
                <span className="limit-value">
                  {quantity && price ? (parseInt(quantity) * parseFloat(price)).toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' }) : 'R$ 0,00'}
                </span>
              </div>
              <div className="limit-item">
                <span>Symbol Limit Exposure:</span>
                <span className="limit-value" style={{ color: '#ef4444' }}>R$ 100M</span>
              </div>
            </div>

            {/* Submit */}
            <button 
              type="submit" 
              className={`submit-btn ${side === 'Buy' ? 'buy' : 'sell'}`}
              disabled={isLoading || !isConnected}
            >
              {isLoading ? (
                <>
                  <RefreshCw size={18} className="animate-spin" />
                  Routing via FIX...
                </>
              ) : (
                <>
                  Submit {side} Order
                </>
              )}
            </button>
          </form>
        </section>

        {/* Right Column - Order Blotter Table */}
        <section className="glass-card" style={{ alignSelf: 'stretch' }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '1.5rem', borderBottom: '1px solid rgba(255, 255, 255, 0.05)', paddingBottom: '0.75rem' }}>
            <h2 style={{ margin: 0, fontSize: '1.25rem', fontFamily: 'Outfit', fontWeight: 600, display: 'flex', alignItems: 'center', gap: '0.5rem' }}>
              <Activity size={20} className="text-emerald-400" />
              Order Execution Blotter
            </h2>
            {blotter.length > 0 && (
              <button 
                onClick={clearBlotter}
                style={{
                  background: 'transparent',
                  border: '1px solid rgba(255, 255, 255, 0.1)',
                  padding: '0.4rem 0.8rem',
                  borderRadius: '6px',
                  fontSize: '0.8rem',
                  color: '#9ca3af',
                  cursor: 'pointer',
                  transition: 'all 0.2s'
                }}
                onMouseOver={(e) => {
                  e.currentTarget.style.borderColor = 'rgba(239, 68, 68, 0.3)';
                  e.currentTarget.style.color = '#fca5a5';
                }}
                onMouseOut={(e) => {
                  e.currentTarget.style.borderColor = 'rgba(255, 255, 255, 0.1)';
                  e.currentTarget.style.color = '#9ca3af';
                }}
              >
                Clear Log
              </button>
            )}
          </div>

          <div className="table-wrapper">
            {blotter.length === 0 ? (
              <div className="empty-state">No orders routed in this session. Use the ticket to place orders.</div>
            ) : (
              <table className="blotter-table">
                <thead>
                  <tr>
                    <th>Time</th>
                    <th>ClOrdID</th>
                    <th>Asset</th>
                    <th>Side</th>
                    <th>Quantity</th>
                    <th>Price</th>
                    <th>Status</th>
                  </tr>
                </thead>
                <tbody>
                  {blotter.map((ord) => {
                    const isPending = ord.clOrdID.startsWith('PEND-');
                    const isErr = ord.status === 'Error';
                    const isAccepted = ord.status === 'Accepted';
                    const isRejected = ord.status === 'Rejected';
                    const isTimeout = ord.status === 'Timeout';

                    let pillClass = 'pending';
                    let pillIcon = <Clock size={12} />;
                    if (isAccepted) {
                      pillClass = 'accepted';
                      pillIcon = <CheckCircle2 size={12} />;
                    } else if (isRejected || isErr) {
                      pillClass = 'rejected';
                      pillIcon = <XCircle size={12} />;
                    } else if (isTimeout) {
                      pillClass = 'timeout';
                      pillIcon = <Clock size={12} />;
                    }

                    return (
                      <tr key={ord.clOrdID} style={{ cursor: isPending ? 'wait' : 'pointer' }} onClick={() => !isPending && setActiveModal(ord)}>
                        <td className="mono-cell">
                          {new Date(ord.timestamp).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit', second: '2-digit' })}
                        </td>
                        <td className="mono-cell" style={{ color: '#60a5fa' }}>
                          {ord.clOrdID}
                        </td>
                        <td>{ord.symbol || '—'}</td>
                        <td>
                          <span className={`side-badge ${ord.side?.toLowerCase() === 'buy' ? 'buy' : 'sell'}`}>
                            {ord.side?.toUpperCase()}
                          </span>
                        </td>
                        <td className="mono-cell">{ord.quantity?.toLocaleString() || '—'}</td>
                        <td className="mono-cell">
                          {ord.price?.toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' }) || '—'}
                        </td>
                        <td>
                          <span className={`status-pill ${pillClass}`}>
                            {pillIcon}
                            <span style={{ marginLeft: '0.25rem' }}>{ord.status}</span>
                          </span>
                        </td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            )}
          </div>
        </section>
      </main>

      {/* Execution Overlay Modal */}
      {activeModal && (
        <div className="execution-overlay" onClick={() => setActiveModal(null)}>
          <div 
            className={`execution-card ${activeModal.status === 'Accepted' ? 'accepted' : 'rejected'}`}
            onClick={(e) => e.stopPropagation()}
          >
            <div className="execution-icon-wrapper">
              {activeModal.status === 'Accepted' ? <CheckCircle2 size={40} /> : <XCircle size={40} />}
            </div>
            
            <h3 className="execution-title">
              Order {activeModal.status === 'Accepted' ? 'Accepted' : 'Rejected'}
            </h3>
            
            <p className="execution-message">
              {activeModal.message}
            </p>

            <div className="execution-details">
              <div className="details-grid">
                <span className="details-label">Client Order ID:</span>
                <span className="details-value" style={{ color: '#60a5fa' }}>{activeModal.clOrdID}</span>

                <span className="details-label">Asset / Symbol:</span>
                <span className="details-value">{activeModal.symbol}</span>

                <span className="details-label">Order Side:</span>
                <span className="details-value" style={{ color: activeModal.side === 'Buy' ? '#10b981' : '#ef4444' }}>
                  {activeModal.side?.toUpperCase()}
                </span>

                <span className="details-label">Quantity:</span>
                <span className="details-value">{activeModal.quantity?.toLocaleString()} Shares</span>

                <span className="details-label">Limit Price:</span>
                <span className="details-value">
                  {activeModal.price?.toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' })}
                </span>
                
                <span className="details-label">Total Value:</span>
                <span className="details-value">
                  {activeModal.quantity && activeModal.price ? (activeModal.quantity * activeModal.price).toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' }) : 'R$ 0,00'}
                </span>
              </div>
            </div>

            <button 
              className="close-modal-btn"
              onClick={() => setActiveModal(null)}
            >
              Acknowledge & Close
            </button>
          </div>
        </div>
      )}
    </div>
  );
}
