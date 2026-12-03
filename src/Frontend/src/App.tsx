import React from 'react';
import { BrowserRouter, Routes, Route, Navigate } from 'react-router-dom';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { AuthProvider } from './context/AuthContext';
import { isMockMode } from './api/mockMode';
import { ProtectedRoute } from './components/layout/ProtectedRoute';
import { AdminLayout } from './components/layout/AdminLayout';
import { Login } from './features/auth';
import { Dashboard } from './features/dashboard';
import { Users } from './features/users';
import { CMS } from './features/content';
import { Matches } from './features/matches';
import { Moderation } from './features/moderation';
import { Analytics } from './features/analytics';
// import { ExpertReview } from './features/analytics/pages/ExpertReview'; // Tạm ẩn trang Gán nhãn coaching.
import { PaymentReturn } from './features/membership/PaymentReturn';
import { MembershipStatistics } from './features/membership';

const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      refetchOnWindowFocus: false,
      retry: 1,
      staleTime: 5000,
    },
  },
});

// Thành phần gốc: khai báo các route và nhà cung cấp React Query.
export const App: React.FC = () => (
  <QueryClientProvider client={queryClient}>
    <AuthProvider>
      <BrowserRouter>
        <Routes>
          <Route path="/membership/payment" element={<PaymentReturn />} />
          <Route path="/login" element={isMockMode ? <Navigate to="/" replace /> : <Login />} />
          <Route element={<ProtectedRoute />}>
            <Route element={<AdminLayout />}>
              <Route path="/" element={<Dashboard />} />
              <Route path="/dashboard" element={<Navigate to="/" replace />} />
              <Route path="/users" element={<Users />} />
              <Route path="/cms" element={<CMS />} />
              <Route path="/matches" element={<Matches />} />
              <Route path="/moderation" element={<Moderation />} />
              <Route path="/analytics" element={<Analytics />} />
              <Route path="/membership" element={<MembershipStatistics />} />
              {/* Tạm ẩn trang Gán nhãn coaching; bỏ comment để hiện lại. */}
              {/* <Route path="/coaching" element={<ExpertReview />} /> */}
            </Route>
          </Route>
          <Route path="*" element={<Navigate to="/" replace />} />
        </Routes>
      </BrowserRouter>
    </AuthProvider>
  </QueryClientProvider>
);

export default App;
