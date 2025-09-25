using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;
using System;
using System.Linq;
using System.Threading;
using System.Collections.Generic;
using SeleniumExtras.WaitHelpers;

public class ESPNLoginLib
{
    public bool FillESPNSWID(string username, string password, ref string? swid, ref string? s2)
    {
        bool success = false;
        ChromeDriver? driver = null;
        const int CodeLength = 6; 

        try
        {
            var chromeOptions = new ChromeOptions();
            chromeOptions.AddArgument("--no-sandbox");
            chromeOptions.AddArgument("--disable-dev-shm-usage");
            chromeOptions.AddArgument("--disable-blink-features=AutomationControlled");
            chromeOptions.AddArgument("--disable-web-security");
            chromeOptions.AddArgument("--allow-running-insecure-content");
            chromeOptions.AddExcludedArgument("enable-automation");
            chromeOptions.AddAdditionalOption("useAutomationExtension", false);
            chromeOptions.AddArgument("--user-agent=Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");

            driver = new ChromeDriver(chromeOptions);

            driver.Manage().Timeouts().PageLoad = TimeSpan.FromSeconds(30);
            driver.Manage().Timeouts().ImplicitWait = TimeSpan.FromSeconds(7);

            Console.WriteLine("Navigating to ESPN login page...");
            driver.Navigate().GoToUrl("https://secure.web.plus.espn.com/identity/login");

            WebDriverWait wait = new WebDriverWait(driver, TimeSpan.FromSeconds(25));

            //enter username
            wait.Until(ExpectedConditions.FrameToBeAvailableAndSwitchToIt(By.Id("oneid-iframe")));


            var emailField = wait.Until(ExpectedConditions.ElementIsVisible(By.CssSelector("input[type='email']")));
            emailField.Clear();
            emailField.SendKeys(username);
            Console.WriteLine("Entered email");

            var continueButton = wait.Until(ExpectedConditions.ElementToBeClickable(By.CssSelector("button[type='submit']")));
            continueButton.Click();
            Console.WriteLine("Clicked Continue");

            //enter password
            IWebElement? passwordField = null;
            try
            {
                Console.WriteLine("Waiting for password field to appear...");
                passwordField = wait.Until(ExpectedConditions.ElementIsVisible(By.CssSelector("input[type='password']")));
            }
            catch (TimeoutException)
            {
                Console.WriteLine("Timeout waiting for password field. Login screen might be stuck or changed.");
                throw;
            }

            passwordField!.Clear();
            passwordField.SendKeys(password);
            Console.WriteLine("Entered password");

            //click login
            var loginButton = wait.Until(ExpectedConditions.ElementToBeClickable(By.CssSelector("button[type='submit']")));
            loginButton.Click();
            Console.WriteLine("Clicked Login");

            // check for confirmation

        
            Thread.Sleep(3000); 

           
            if (driver.Url.Contains("login") || driver.Url.Contains("identity"))
            {
                Console.WriteLine("Still on identity page. Checking for confirmation code prompt...");

                Console.WriteLine("ESPN may be sending you a confirmation code via email.");
                Console.WriteLine("Please check your email inbox for the 6-digit code.");
                Console.WriteLine("Taking a moment to allow email delivery...");

                Thread.Sleep(5000);

                IReadOnlyCollection<IWebElement>? codeFields = null;

                try
                {
   
                    WebDriverWait codeWait = new WebDriverWait(driver, TimeSpan.FromSeconds(30));
                    
                    
                    codeFields = codeWait.Until(d =>
                    {
                        var fields = d.FindElements(By.CssSelector("input[id^='otp-code-input-']"));
                        if (fields.Count == CodeLength) return fields;

                        fields = d.FindElements(By.CssSelector("input.field.form-control[type='tel']"));
                        if (fields.Count == CodeLength) return fields;
                        
                        fields = d.FindElements(By.CssSelector("input[autocomplete='one-time-code']"));
                        if (fields.Count == CodeLength) return fields;
                        
                        fields = d.FindElements(By.CssSelector("input[type='text'][maxlength='1']"));
                        if (fields.Count == CodeLength) return fields;
                        
                        fields = d.FindElements(By.CssSelector("input[type='tel'][maxlength='1']"));
                        if (fields.Count == CodeLength) return fields;
                        
                        throw new NoSuchElementException($"Could not find {CodeLength} digit input boxes.");
                    });
                    
                    Console.WriteLine($"Found {codeFields.Count} confirmation code input boxes!");

                    string? confirmationCode = null;
                    int attempts = 0;
                    const int maxAttempts = 3;
                    
                    while (attempts < maxAttempts && string.IsNullOrEmpty(confirmationCode))
                    {
                        Console.WriteLine("CONFIRMATION CODE REQUIRED");
                        Console.WriteLine("Check your email for the 6-digit ESPN confirmation code");
                        Console.WriteLine($"Attempt {attempts + 1} of {maxAttempts}");
                        Console.Write($"Enter the {CodeLength}-digit code: ");
                        
                        confirmationCode = Console.ReadLine()?.Trim();
                        
                        if (string.IsNullOrEmpty(confirmationCode))
                        {
                            Console.WriteLine("No code entered. Please try again.");
                            attempts++;
                            Thread.Sleep(1000);
                        }
                        else if (confirmationCode.Length != CodeLength)
                        {
                            Console.WriteLine($"Code must be exactly {CodeLength} digits. You entered {confirmationCode.Length} characters.");
                            confirmationCode = null;
                            attempts++;
                            Thread.Sleep(1000);
                        }
                        else if (!confirmationCode.All(char.IsDigit))
                        {
                            Console.WriteLine("Code must contain only digits (0-9).");
                            confirmationCode = null; 
                            attempts++;
                            Thread.Sleep(1000);
                        }
                    }

                    if (string.IsNullOrEmpty(confirmationCode))
                    {
                        Console.WriteLine($"Failed to get valid confirmation code after {maxAttempts} attempts. Cannot proceed.");
                        return false;
                    }

                    Console.WriteLine($"Valid {CodeLength}-digit code received. Filling input boxes...");

                    for (int i = 0; i < CodeLength; i++)
                    {
                        try
                        {
                            var field = codeFields.ElementAt(i);
                            

                            if (field.Displayed && field.Enabled)
                            {

                                field.Clear();
                                field.SendKeys(confirmationCode[i].ToString());
                                Console.WriteLine($"Entered digit {i + 1}: {confirmationCode[i]}");
                                

                                Thread.Sleep(200);
                            }
                            else
                            {
                                Console.WriteLine($"Code box {i + 1} is not interactable. Stopping code input.");
                                return false;
                            }
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"Error filling code box {i + 1}: {ex.Message}");
                            return false;
                        }
                    }
                    
                    Console.WriteLine($"Successfully entered all {CodeLength} digits.");


                    Thread.Sleep(1000);
                    
                    try
                    {
                        var submitCodeButton = wait.Until(ExpectedConditions.ElementToBeClickable(By.Id("BtnSubmit")));
                        submitCodeButton.Click();
                        Console.WriteLine("Clicked Continue button for confirmation code.");
                    }
                    catch (TimeoutException)
                    {
                        try
                        {
                            var submitBtn = wait.Until(ExpectedConditions.ElementToBeClickable(By.CssSelector("button[type='submit'], button.btn-submit, button:contains('Continue'), input[type='submit']")));
                            submitBtn.Click();
                            Console.WriteLine("Clicked Submit button (alternative selector).");
                        }
                        catch
                        {
                            Console.WriteLine("Could not find submit button for confirmation code.");
                            return false;
                        }
                    }

                }
                catch (TimeoutException)
                {
                    Console.WriteLine($"Timeout: Could not find {CodeLength} confirmation code input fields.");
                    Console.WriteLine("This might mean:");
                    Console.WriteLine("- The page structure has changed");
                    Console.WriteLine("- The login was successful but redirect is slow");
                    Console.WriteLine("- There was an error with the credentials");
                    return false;
                }
                catch (NoSuchElementException ex)
                {
                    Console.WriteLine($"Could not locate confirmation code inputs: {ex.Message}");
                    return false;
                }
            }
            else
            {
                Console.WriteLine("URL changed after login - no 2FA required or already redirected.");
            }

            driver.SwitchTo().DefaultContent();

            Console.WriteLine("⏳ Waiting for successful login redirect...");

            try
            {
                WebDriverWait redirectWait = new WebDriverWait(driver, TimeSpan.FromSeconds(45));
                redirectWait.Until(d =>
                {
                    var url = d.Url;
                    bool redirected = !url.Contains("login") && !url.Contains("identity");
                    if (!redirected)
                    {
                        Console.WriteLine($"Still waiting... Current URL: {url}");
                    }
                    return redirected;
                });
            }
            catch (TimeoutException)
            {
                Console.WriteLine("Timeout waiting for redirect. Login may have failed.");
                Console.WriteLine($"Current URL: {driver.Url}");
                return false;
            }

            Console.WriteLine($"Login successful! Redirected to: {driver.Url}");

            Console.WriteLine("Navigating to ESPN main page...");
            driver.Navigate().GoToUrl("https://www.espn.com/");
            Thread.Sleep(4000);

            // extract cookies
            Console.WriteLine("Extracting authentication cookies...");
            var cookies = driver.Manage().Cookies.AllCookies;
            
            foreach (var cookie in cookies)
            {
                if (cookie.Name.Equals("SWID", StringComparison.OrdinalIgnoreCase))
                {
                    swid = cookie.Value;
                    Console.WriteLine($"SWID found: {swid}");
                }
                else if (cookie.Name.Equals("espn_s2", StringComparison.OrdinalIgnoreCase))
                {
                    s2 = cookie.Value;
                    string truncatedS2 = s2.Length > 50 ? s2.Substring(0, 50) + "..." : s2;
                    Console.WriteLine($"espn_s2 found (truncated): {truncatedS2}");
                }
            }

            if (!string.IsNullOrEmpty(swid) && !string.IsNullOrEmpty(s2))
            {
                success = true;
                Console.WriteLine("SUCCESS: Both authentication cookies retrieved successfully!");
            }
            else
            {
                Console.WriteLine("FAILED: Missing required cookies");
                Console.WriteLine($"SWID present: {!string.IsNullOrEmpty(swid)}");
                Console.WriteLine($"espn_s2 present: {!string.IsNullOrEmpty(s2)}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Unexpected error: {ex.Message}");
            Console.WriteLine($"Stack trace: {ex.StackTrace}");
        }
        finally
        {
            try 
            { 
                driver?.Quit(); 
                Console.WriteLine("Browser closed.");
            } 
            catch { }
        }

        return success;
    }
}