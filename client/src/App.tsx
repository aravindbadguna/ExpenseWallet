import { useEffect, useState } from 'react';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { AuthForm } from './components/AuthForm';
import { Dashboard } from './components/Dashboard';
import type { AuthResponse } from './types/api';

const queryClient = new QueryClient();

export default function App() {
  const [user, setUser] = useState<AuthResponse | null>(() => {
    const saved = localStorage.getItem('ew_user');
    return saved ? JSON.parse(saved) : null;
  });

  const handleLogout = () => {
    localStorage.removeItem('ew_token');
    localStorage.removeItem('ew_user');
    queryClient.clear();
    setUser(null);
  };

  useEffect(() => {
    window.addEventListener('ew:unauthorized', handleLogout);
    return () => window.removeEventListener('ew:unauthorized', handleLogout);
  }, []);

  return (
    <QueryClientProvider client={queryClient}>
      {user ? (
        <Dashboard user={user} onLogout={handleLogout} />
      ) : (
        <AuthForm onAuthenticated={setUser} />
      )}
    </QueryClientProvider>
  );
}