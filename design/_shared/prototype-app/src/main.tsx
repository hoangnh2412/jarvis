import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { BrowserRouter } from 'react-router-dom'
import { PrimeReactProvider } from '@primereact/core'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { Toaster, kitPrimeReactConfig } from '@platform/core'
import App from './App'
import { configureAppHttp } from './app/http'
import { installPlatformHttpMock } from './mocks/platformHttpMock'
import { installSettingsFetchMock } from './mocks/settingsFetchMock'
import './index.css'

// MỘT lần, TRƯỚC render — mọi call* của mọi module dùng chung instance này
configureAppHttp()

// Prototype: không có backend thật — chặn ở tầng HTTP để mọi page kit chạy ĐÚNG đường mặc định
// (không controlled props), có state trong bộ nhớ cho cả phiên chạy.
installPlatformHttpMock()
installSettingsFetchMock()

const queryClient = new QueryClient({
  defaultOptions: { queries: { retry: false, refetchOnWindowFocus: false } },
})

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <BrowserRouter>
      <PrimeReactProvider {...kitPrimeReactConfig}>
        <QueryClientProvider client={queryClient}>
          <App />
          <Toaster />
        </QueryClientProvider>
      </PrimeReactProvider>
    </BrowserRouter>
  </StrictMode>,
)
