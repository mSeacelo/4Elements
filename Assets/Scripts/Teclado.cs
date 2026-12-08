using UnityEngine;
#if !ENABLE_LEGACY_INPUT_MANAGER && ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public enum Tecla { Esquerda, Direita, Cima, A, D, W, Espaco, E, L, P, G, Enter, Esc, M, Um, Dois, Q, R, F, J, K, Cedilha, ShiftDireito }

/// Lê o teclado tanto com o Input Manager antigo quanto com o Input System novo (padrão da Unity 6),
/// então o jogo roda sem mexer em Project Settings.
public static class Teclado
{
#if ENABLE_LEGACY_INPUT_MANAGER
    static KeyCode Cod(Tecla t)
    {
        switch (t)
        {
            case Tecla.Esquerda: return KeyCode.LeftArrow;
            case Tecla.Direita:  return KeyCode.RightArrow;
            case Tecla.Cima:     return KeyCode.UpArrow;
            case Tecla.A:        return KeyCode.A;
            case Tecla.D:        return KeyCode.D;
            case Tecla.W:        return KeyCode.W;
            case Tecla.Espaco:   return KeyCode.Space;
            case Tecla.E:        return KeyCode.E;
            case Tecla.P:        return KeyCode.P;
            case Tecla.L:        return KeyCode.L;
            case Tecla.G:        return KeyCode.G;
            case Tecla.Q: return KeyCode.Q;
            case Tecla.R: return KeyCode.R;
            case Tecla.F: return KeyCode.F;
            case Tecla.J: return KeyCode.J;
            case Tecla.K: return KeyCode.K;
            case Tecla.Cedilha: return KeyCode.Semicolon;
            case Tecla.ShiftDireito: return KeyCode.RightShift;
            case Tecla.Enter:    return KeyCode.Return;
            case Tecla.Esc:      return KeyCode.Escape;
            case Tecla.M:        return KeyCode.M;
            case Tecla.Um:       return KeyCode.Alpha1;
            default:             return KeyCode.Alpha2;
        }
    }

    public static bool Apertou(Tecla t)
    {
        if (t == Tecla.Enter && Input.GetKeyDown(KeyCode.KeypadEnter)) return true;
        return Input.GetKeyDown(Cod(t));
    }

    public static bool Segurando(Tecla t) { return Input.GetKey(Cod(t)); }

#elif ENABLE_INPUT_SYSTEM
    static Key Cod(Tecla t)
    {
        switch (t)
        {
            case Tecla.Esquerda: return Key.LeftArrow;
            case Tecla.Direita:  return Key.RightArrow;
            case Tecla.Cima:     return Key.UpArrow;
            case Tecla.A:        return Key.A;
            case Tecla.D:        return Key.D;
            case Tecla.W:        return Key.W;
            case Tecla.Espaco:   return Key.Space;
            case Tecla.E:        return Key.E;
            case Tecla.P:        return Key.P;
            case Tecla.L:        return Key.L;
            case Tecla.G:        return Key.G;
            case Tecla.Q: return Key.Q;
            case Tecla.R: return Key.R;
            case Tecla.F: return Key.F;
            case Tecla.J: return Key.J;
            case Tecla.K: return Key.K;
            case Tecla.Cedilha: return Key.Semicolon;
            case Tecla.ShiftDireito: return Key.RightShift;
            case Tecla.Enter:    return Key.Enter;
            case Tecla.Esc:      return Key.Escape;
            case Tecla.M:        return Key.M;
            case Tecla.Um:       return Key.Digit1;
            default:             return Key.Digit2;
        }
    }

    public static bool Apertou(Tecla t)
    {
        var k = Keyboard.current;
        if (k == null) return false;
        if (t == Tecla.Enter && k.numpadEnterKey.wasPressedThisFrame) return true;
        return k[Cod(t)].wasPressedThisFrame;
    }

    public static bool Segurando(Tecla t)
    {
        var k = Keyboard.current;
        return k != null && k[Cod(t)].isPressed;
    }
#else
    public static bool Apertou(Tecla t) { return false; }
    public static bool Segurando(Tecla t) { return false; }
#endif
}
