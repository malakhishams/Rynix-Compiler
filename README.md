# Rynix Compiler

A compiler for **Rynix**, a statically typed language with Python-like syntax and Kotlin-style typing. Built as a team project for the Compiler Theory course at FCIS, Ain Shams University.

The Rynix language specification and the starter template for each phase were provided by the faculty.

## Phases

| Phase | What it does | Folder |
|---|---|---|
| 1. Scanner | Turns source code into tokens and reports lexical errors | [`phase1 - scanner`](phase1%20-%20scanner) |
| 2. Parser | Recursive descent parser that builds a parse tree and reports syntax errors | [`phase2 - parser`](phase2%20-%20parser) |
| 3. Semantic analyzer | Builds a scoped symbol table and checks the program's meaning | [`phase3 - semamtic analysis`](phase3%20-%20semamtic%20analysis) |

Each phase is a standalone Windows Forms app that builds on the one before it.

## Sample Rynix code

```kotlin
fun add(a: Int, b: Int): Int {
    return a + b
}

fun main(): Void {
    var total: Int = 0
    for i in 1..5 {
        total = add(total, i)
    }
    print(total)
}
```

## Getting started

**Requirements:** Windows, Visual Studio and .NET Framework 4.5.2 (developer pack).

1. Clone the repository.
2. Open the `Rynix_Compiler.csproj` file inside the phase you want.
3. Paste your Rynix code and compile.

Phase 3 shows the tokens, parse tree, symbol table and errors.

## Documentation

- [Rynix language specification](Rynix%20Programming%20Language.pdf) (provided by the faculty)
- [Regular expressions for tokens](phase1%20-%20scanner/RE%20for%20Tokens.pdf) (Phase 1)
- [Context-free grammar rules](phase2%20-%20parser/CFG%20rules.pdf) (Phase 2)

## Team

- [Malak Hisham](https://github.com/malakhishams)
- [Nada Ahmed](https://github.com/Nada-ASamir)
- [Menna Mahmoud](https://github.com/mennatullah-9)
- [Haneen Tarek](https://github.com/Haneen-Tarek1)
- [Norhan Ayman](https://github.com/Nouleen)
- [Mona Saber](https://github.com/MonaDevaa)