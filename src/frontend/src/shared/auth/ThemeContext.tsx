import { useState, useEffect } from "react";
import type { ReactNode } from "react";
import { ThemeContext, type Theme } from "./useTheme";

function resolveInitialTheme(): Theme {
  const saved = localStorage.getItem("ui-theme");
  if (saved === "aurora" || saved === "sunrise" || saved === "ocean") return saved;
  return "ocean";
}

export function ThemeProvider({ children }: { children: ReactNode }) {
  const [theme, setThemeState] = useState<Theme>(resolveInitialTheme);

  function setTheme(newTheme: Theme) {
    setThemeState(newTheme);
    localStorage.setItem("ui-theme", newTheme);
    document.documentElement.setAttribute("data-theme", newTheme);
  }

  useEffect(() => {
    document.documentElement.setAttribute("data-theme", theme);
  }, [theme]);

  return (
    <ThemeContext.Provider value={{ theme, setTheme }}>
      {children}
    </ThemeContext.Provider>
  );
}
