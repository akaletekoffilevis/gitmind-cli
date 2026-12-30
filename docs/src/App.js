import React from 'react';
import { BrowserRouter, Routes, Route, Link, NavLink } from 'react-router-dom';
import Home from './pages/Home';
import Commands from './pages/Commands';
import Config from './pages/Config';
import AI from './pages/AI';
import Auto from './pages/Auto';
import './App.css';

function App() {
  return (
    <BrowserRouter>
      <nav className="navbar">
        <div className="nav-brand">GitMind CLI</div>
        <ul className="nav-links">
          <li><NavLink to="/">Home</NavLink></li>
          <li><NavLink to="/commands">Commands</NavLink></li>
          <li><NavLink to="/config">Configuration</NavLink></li>
          <li><NavLink to="/ai">AI Providers</NavLink></li>
          <li><NavLink to="/auto">Auto Workflow</NavLink></li>
        </ul>
      </nav>
      <main className="main-content">
        <Routes>
          <Route path="/" element={<Home />} />
          <Route path="/commands" element={<Commands />} />
          <Route path="/config" element={<Config />} />
          <Route path="/ai" element={<AI />} />
          <Route path="/auto" element={<Auto />} />
        </Routes>
      </main>
      <footer className="footer">
        <p>GitMind CLI - AI-Powered Git Workflow Automation | MIT License</p>
      </footer>
    </BrowserRouter>
  );
}

export default App;