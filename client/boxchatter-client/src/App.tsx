import { Route, Routes } from 'react-router-dom';
import { SystemCheckPage } from '@/pages/SystemCheckPage';

export function App() {
  return (
    <Routes>
      <Route path="/" element={<SystemCheckPage />} />
    </Routes>
  );
}

export default App;
